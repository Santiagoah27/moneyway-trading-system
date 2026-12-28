import com.dukascopy.api.*;
import java.io.File;
import java.lang.reflect.Proxy;
import java.util.AbstractList;

// Only an in-process synthetic IHistory. No SDK client or network.
public final class NQArchiveOffline {
    private static int requests;
    private static String mode;
    private static File dir;

    private static class Bar implements IBar {
        private final long t;
        private final double offset;
        Bar(long t, double offset) { this.t = t; this.offset = offset; }
        public long getTime() { return t; }
        public double getVolume() { return t % 420000 == 0 ? 0 : 2; }
        public double getOpen() { return 10 + offset; }
        public double getHigh() { return getOpen() + (getVolume() == 0 ? 0 : 1); }
        public double getLow() { return getOpen(); }
        public double getClose() { return getOpen(); }
    }

    private static <T> T stub(Class<T> type) {
        return type.cast(Proxy.newProxyInstance(type.getClassLoader(), new Class<?>[]{type}, (p,m,a) -> {
            switch (m.getName()) {
                case "getType": return mode.equals("live") ? IEngine.Type.LIVE : IEngine.Type.DEMO;
                case "getRunMode": return mode.equals("remote") ? IEngine.RunMode.REMOTE : IEngine.RunMode.LOCAL;
                case "getEngine": return stub(IEngine.class);
                case "getHistory": return stub(IHistory.class);
                case "getConsole": return stub(IConsole.class);
                case "getFilesDir": return dir;
                case "getErr": return System.out;
                case "stop": return null;
                case "isStopped": return false;
                case "getBars":
                    int n = requests++;
                    long start = 1543694400000L + n/2 * 1555200000L;
                    long end = Math.min(start + 1555200000L, 1638334800000L);
                    boolean ask = n%2 == 1;
                    if (n >= 122 || !a[0].toString().equals("USATECH.IDX/USD") || a[1] != Period.ONE_MIN ||
                        a[2] != (ask ? OfferSide.ASK : OfferSide.BID) || a[3] != Filter.NO_FILTER ||
                        (long)a[4] != start || (long)a[5] != end - 60000) throw new AssertionError();
                    return new AbstractList<IBar>() {
                        public int size() { return (int)((end-start)/60000); }
                        public IBar get(int i) {
                            return new Bar(start + (mode.equals("duplicate") && i == 1 ? 0 : i)*60000L,
                                           ask ? (mode.equals("cross") ? -1 : 0.25) : 0);
                        }
                    };
                default: throw new AssertionError(m.getName());
            }
        }));
    }

    public static void main(String[] args) throws Exception {
        dir = new File(args[0]);
        mode = args[1];
        new NQRawArchiveV1().onStart(stub(IContext.class));
        System.out.println("synthetic=" + requests);
        if (requests != Integer.parseInt(args[2])) throw new AssertionError();
    }
}
