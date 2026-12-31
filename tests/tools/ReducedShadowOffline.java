import com.dukascopy.api.*;
import java.io.File;
import java.lang.reflect.Proxy;
import java.util.Collections;

// Fake API and virtual clock only. No client, platform or transport.
public class ReducedShadowOffline extends ReducedShadow {
    private static long clock;
    private static File home;
    private static int queries;
    private static boolean live;
    private static final Instrument INDEX = Instrument.fromString("USATECH.IDX/USD");

    long now() { return clock; }
    static void check(boolean ok) { if (!ok) throw new AssertionError(); }

    static IBar bar(long t, double price) {
        return (IBar) Proxy.newProxyInstance(IBar.class.getClassLoader(), new Class[]{IBar.class},
            (p,m,a) -> {
                if (m.getName().equals("getTime")) return t;
                if (m.getName().equals("getVolume")) return 1.;
                return price;
            });
    }

    static <T> T stub(Class<T> type) {
        return type.cast(Proxy.newProxyInstance(type.getClassLoader(), new Class[]{type},
            (p,m,a) -> {
                switch (m.getName()) {
                    case "getFilesDir": return home;
                    case "getEngine": return stub(IEngine.class);
                    case "getType": return live ? IEngine.Type.LIVE : IEngine.Type.DEMO;
                    case "getRunMode": return IEngine.RunMode.LOCAL;
                    case "getSubscribedInstruments": return Collections.singleton(INDEX);
                    case "isStopped": return false;
                    case "stop": return null;
                    case "getHistory": return stub(IHistory.class);
                    case "getBars":
                        check(a[0].equals(INDEX) && a[1].equals(Period.ONE_MIN)
                              && a[3] == Filter.NO_FILTER && (int)a[4]==1 && (int)a[6]==0);
                        queries++;
                        return Collections.singletonList(bar((long)a[5], a[2]==OfferSide.BID ? 99.99 : 100.01));
                    default: throw new AssertionError(m.getName());
                }
            }));
    }

    public static void main(String[] args) throws Exception {
        home = new File(args[0]);
        long open = Long.parseLong(args[1]);
        File inbox = new File(home,"MWReduced-"+open);
        check(inbox.mkdir());
        File pulse = new File(inbox,"heartbeat");
        check(pulse.createNewFile());
        clock = open-60000;
        check(pulse.setLastModified(clock));
        live = true;
        new ReducedShadowOffline().onStart(stub(IContext.class));
        check(queries==0);
        live = false;
        ReducedShadowOffline reader = new ReducedShadowOffline();
        reader.onStart(stub(IContext.class));
        check(queries==20);
        new ReducedShadowOffline().onStart(stub(IContext.class));
        check(queries==20);
        for (int k=0; k<390; ++k) {
            long t = open+60000L*k;
            clock=t+60300;
            check(pulse.setLastModified(clock));
            reader.onBar(INDEX,Period.ONE_MIN,bar(t,100.01),bar(t,99.99));
        }
        check(inbox.list((f,n) -> n.endsWith(".pair")).length==42);
    }
}
