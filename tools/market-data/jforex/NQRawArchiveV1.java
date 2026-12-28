import com.dukascopy.api.*;
import java.io.*;
import java.nio.charset.StandardCharsets;
import java.security.DigestOutputStream;
import java.security.MessageDigest;
import java.util.List;

// JForex Desktop local Demo. No subscriptions, orders, credentials or full access.
// A separate custody monitor must authorize each side and acknowledge every result.
public final class NQRawArchiveV1 implements IStrategy {
    private static final String PLAN = "82bc9e417ce9a7fed782f3a1a8981f9acebfdc5370ee18923e5435b090f15e7d";
    private static final String SYMBOL = "USATECH.IDX/USD";
    private static final long FIRST = 1543694400000L, END = 1638334800000L;
    private static final long MINUTE = 60000L, STEP = 25920 * MINUTE;
    private File dir;
    private String run;
    private int seq;

    private static void check(boolean value) throws IOException {
        if (!value) throw new IOException("Guard");
    }

    private File marker(String name) {
        return new File(dir, name);
    }

    private static void local(IContext c) throws IOException {
        check(!c.isStopped() && c.getEngine().getType() == IEngine.Type.DEMO
                && c.getEngine().getRunMode() == IEngine.RunMode.LOCAL);
    }

    private void save(String name, String value) throws IOException {
        File file = marker(name);
        check(file.createNewFile());
        try (FileOutputStream stream = new FileOutputStream(file)) {
            stream.write((value + "\n").getBytes(StandardCharsets.US_ASCII));
            stream.getFD().sync();
        }
    }

    private String read(String name) throws IOException {
        File file = marker(name);
        check(file.isFile() && file.length() > 0 && file.length() < 512);
        byte[] data = new byte[(int)file.length()];
        try (DataInputStream stream = new DataInputStream(new FileInputStream(file))) {
            stream.readFully(data);
            check(stream.read() == -1 && data[data.length - 1] == '\n');
        }
        return new String(data, 0, data.length - 1, StandardCharsets.US_ASCII);
    }

    private void fresh(File marker) throws IOException {
        long age = System.currentTimeMillis() - marker.lastModified();
        check(marker.isFile() && age >= -500 && age < 2500);
    }

    private void await(IContext c, String name, String value) throws Exception {
        long since = System.nanoTime();
        while (!marker(name).isFile()) {
            check(!c.isStopped() && !marker(run + ".halt").exists()
                    && System.nanoTime() - since < 10000000000L);
            Thread.sleep(50);
        }
        local(c);
        check(!marker(run + ".halt").exists() && read(name).equals(value));
        fresh(marker(name));
    }

    private String persist(List<IBar> bars, long first, long last) throws Exception {
        File pending = marker(seq + ".part");
        check(pending.createNewFile());
        MessageDigest digest = MessageDigest.getInstance("SHA-256");
        boolean valid = bars != null && bars.size() == 1 + (last - first) / MINUTE;
        long expected = first;
        try (FileOutputStream file = new FileOutputStream(pending);
             BufferedOutputStream out = new BufferedOutputStream(new DigestOutputStream(file, digest))) {
            check(bars != null && bars.size() <= 25920);
            for (IBar b : bars) {
                long t = b.getTime();
                double o = b.getOpen(), h = b.getHigh(), l = b.getLow(), c = b.getClose(), v = b.getVolume();
                // Same byte order and decimal rendering as the sealed qualification reader.
                String line = t + "," + o + "," + h + "," + l + "," + c + "," + v + "\n";
                out.write(line.getBytes(StandardCharsets.US_ASCII));
                valid &= t == expected && Double.isFinite(h) && Double.isFinite(v) && v >= 0
                        && l > 0 && l <= Math.min(o, c) && Math.max(o, c) <= h && (v > 0 || h == l);
                expected += MINUTE;
            }
            out.flush();
            file.getFD().sync();
        }
        check(valid && expected == last + MINUTE);
        StringBuilder hash = new StringBuilder();
        for (byte b : digest.digest()) hash.append(Integer.toHexString(256 + (b & 255)).substring(1));
        return hash.toString();
    }

    private void acquire(IContext c) throws Exception {
        local(c);
        Instrument symbol = Instrument.fromString(SYMBOL);
        check(symbol != null && SYMBOL.equals(symbol.toString()));
        dir = new File(c.getFilesDir(), "NQRaw_82bc9e417ce9");
        fresh(marker("ready"));
        String[] ticket = read("ready").split(" ");
        check(ticket.length == 3 && ticket[0].equals(PLAN) && ticket[1].matches("[0-9a-f]{32}"));
        run = ticket[1];
        seq = Integer.parseInt(ticket[2]);
        check(seq >= 1 && seq <= 122 && !marker(run + ".halt").exists());
        long start = System.nanoTime();
        save(run + ".start", PLAN + " " + seq);
        IHistory history = c.getHistory();
        for (; seq <= 122; seq++) {
            long first = FIRST + (seq - 1) / 2 * STEP;
            long last = Math.min(END, first + STEP) - MINUTE;
            check(first <= last && last < END);
            OfferSide side = seq % 2 == 1 ? OfferSide.BID : OfferSide.ASK;
            String request = run + " " + PLAN + " " + seq + " " + first + " " + last + " " + side.name();
            local(c);
            check(!marker(seq + ".sent").exists() && !marker(seq + ".part").exists());
            save(run + "." + seq + ".request", request);
            await(c, seq + ".ok", request);
            check(System.nanoTime() - start < 600000000000L);
            long sent = System.currentTimeMillis();
            save(seq + ".sent", request + " " + sent);
            local(c);
            fresh(marker(seq + ".ok"));
            check(!marker(run + ".halt").exists());
            List<IBar> rows = history.getBars(symbol, Period.ONE_MIN, side, Filter.NO_FILTER, first, last);
            long end = System.currentTimeMillis();
            String hash = persist(rows, first, last);
            save(seq + ".result", request + " " + sent + " " + end + " " + rows.size() + " " + hash);
            await(c, seq + ".ack", run + " " + hash);
        }
        save(run + ".complete", PLAN);
    }

    public void onStart(IContext c) throws JFException {
        try {
            acquire(c);
        } catch (Exception ex) {
            String reason = "NQRawArchiveV1 STOP " + seq + " " + ex.getClass().getSimpleName();
            c.getConsole().getErr().println(reason);
            try {
                if (run != null && marker(run + ".start").exists()) save(run + ".error", reason);
            } catch (IOException ignored) { }
        } finally {
            c.stop();
        }
    }

    public void onTick(Instrument i, ITick t) {}
    public void onBar(Instrument i, Period p, IBar a, IBar b) {}
    public void onAccount(IAccount a) {}
    public void onMessage(IMessage m) {}
    public void onStop() {}
}
