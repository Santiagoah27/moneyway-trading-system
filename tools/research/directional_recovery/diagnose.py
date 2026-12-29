"""Generate an offline reproducer for the two no-bars paths. Extract only the writer."""
from pathlib import Path
from hashlib import sha256

BASE = Path("C:/MoneyWay/session")
old = BASE / "nq-opening-direction-replica-v1-fdd9df94"
station = BASE / "nq-history-check-v1-79fcdc1a"
source = (old / "NQDirectionV1.java").read_text(encoding="utf8")
if sha256(source.encode()).hexdigest() != "f9f858129f668257ae05fe73b54698d83ff9cfbe6ef83df80866f21395d0b191":
    raise RuntimeError("Historical reader changed")
out = source[:source.index("// JForex")] + """public class PersistDiagnosis {
private File dir; private int seq; private static final long MINUTE = 60000L;
"""
out += source[source.index("    private static void check"):source.index("    private static void local")]
out += source[source.index("    private String persist"):source.index("    private void acquire")]
out += """
    public static void main(String[] args) throws Exception {
        PersistDiagnosis instance = new PersistDiagnosis();
        instance.dir = new File(args[0]);
        for (int i=1;i<=2;i++) {
            instance.seq=i;
            try {
                instance.persist(i==1 ? java.util.Collections.<IBar>emptyList() : null,1322663400000L,1324218540000L);
                throw new AssertionError("Expected failure");
            } catch (IOException ex) {
                File f = new File(instance.dir,i+".part");
                if (!f.exists() || f.length()!=0 || !ex.getMessage().equals("Guard")) throw ex;
                System.out.println(i+" "+ex+" "+ex.getStackTrace()[1]+" bytes="+f.length());
            }
        }
    }
}
"""
if "getBars(" in out:
    raise RuntimeError("Unexpected history access")
folder = station / "verify/failure"
folder.mkdir(exist_ok=True)
target = folder / "PersistDiagnosis.java"
if target.exists():
    if target.read_text(encoding="utf8") != out:
        raise RuntimeError("Reproducer drift")
else:
    with target.open("x", encoding="utf8") as f:
        f.write(out)
