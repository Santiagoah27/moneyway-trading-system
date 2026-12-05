#property strict
#property description "Bounded demo US100 tick diagnostic. Keep Algo Trading disabled."

input string SessionNonce = ""; // Copy the coordinator's 64-character nonce.
input string UnattendedWindowNonce = ""; // Use only with an approved unattended window; leave SessionNonce blank.

#include "MoneyWayCorrelatedTickDecision.mqh"

string root = "";
string active_nonce = "", window_root = "", window_plan_hash = "";
int window_lock = INVALID_HANDLE, window_index = 0, window_max = 0;
long window_from = 0, window_until = 0, window_lease_ms = 0, window_login = 0;
long slot_until = 0, slot_lease_ms = 0;
ulong window_started_ms = 0, slot_started_ms = 0;
bool unattended = false, window_closed = false, window_run_verified = false;
string ready_token = "";
string request_hash = "";
string context_hash = "";
int session_lock = INVALID_HANDLE;
ulong started_ms = 0, armed_ms = 0, handler_ms = 0;
long limit_ms = 0, capture_limit_ms = 0;
long callback_count = 0, armed_callback_count = 0;
long cached_callbacks = 0;
bool armed = false, finished = false;
MqlTick baseline, captured;
int tick_error = 0;
string execution_evidence = "";

string Q(string value)
{
    StringReplace(value, "\\", "\\\\");
    StringReplace(value, "\"", "\\\"");
    StringReplace(value, "\r", "\\r");
    StringReplace(value, "\n", "\\n");
    StringReplace(value, "\t", "\\t");
    return "\"" + value + "\"";
}

string B(bool value) { return value ? "true" : "false"; }

string Native(datetime value)
{
    if(value <= 0) return "null";
    return "{\"raw\":" + (string)(long)value + ",\"display\":" +
        Q(TimeToString(value, TIME_DATE | TIME_SECONDS)) + "}";
}

bool HexNonce(string nonce)
{
    if(StringLen(nonce) != 64) return false;
    for(int i = 0; i < 64; i++)
        if(StringFind("0123456789abcdef", StringSubstr(nonce, i, 1)) < 0) return false;
    return true;
}

bool ReadText(string name, string &text, string &hash)
{
    int file = FileOpen(root + name, FILE_READ | FILE_BIN | FILE_COMMON | FILE_SHARE_READ);
    if(file == INVALID_HANDLE) return false;
    ulong size = FileSize(file);
    if(size == 0 || size > 32768) { FileClose(file); return false; }
    uchar bytes[], key[], digest[];
    uint read = FileReadArray(file, bytes, 0, (int)size);
    FileClose(file);
    if(read != size || CryptEncode(CRYPT_HASH_SHA256, bytes, key, digest) != 32) return false;
    hash = "";
    for(int i = 0; i < 32; i++) hash += StringFormat("%02x", (int)digest[i]);
    text = CharArrayToString(bytes, 0, (int)size, CP_UTF8);
    return true;
}

// Payloads omit the final newline. Publish adds the single wire terminator.
bool Publish(string name, string text)
{
    string target = root + name;
    string pending = target + ".pending";
    if(FileIsExist(target, FILE_COMMON) || FileIsExist(pending, FILE_COMMON)) return false;
    int file = FileOpen(pending, FILE_READ | FILE_WRITE | FILE_BIN | FILE_COMMON);
    if(file == INVALID_HANDLE) return false;
    if(FileSize(file) != 0) { FileClose(file); return false; }
    uchar bytes[];
    int count = StringToCharArray(text + "\n", bytes, 0, WHOLE_ARRAY, CP_UTF8) - 1;
    ResetLastError();
    uint written = FileWriteArray(file, bytes, 0, count);
    FileFlush(file);
    int error = GetLastError();
    FileClose(file);
    if(written != count || error != 0) return false;
    return FileMove(pending, FILE_COMMON, target, FILE_COMMON);
}

string Identity()
{
    return "{\"company\":" + Q(AccountInfoString(ACCOUNT_COMPANY)) +
        ",\"server\":" + Q(AccountInfoString(ACCOUNT_SERVER)) +
        ",\"demo\":" + B(AccountInfoInteger(ACCOUNT_TRADE_MODE) == ACCOUNT_TRADE_MODE_DEMO) +
        ",\"symbol\":" + Q(_Symbol) +
        ",\"connected\":" + B((bool)TerminalInfoInteger(TERMINAL_CONNECTED)) +
        ",\"algo_trading_enabled\":" + B((bool)TerminalInfoInteger(TERMINAL_TRADE_ALLOWED)) + "}";
}

bool SourceSafe()
{
    bool custom = false;
    return _Symbol == "US100" && SymbolExist(_Symbol, custom) && !custom &&
        AccountInfoString(ACCOUNT_COMPANY) == "OANDA Global Markets Limited" &&
        AccountInfoString(ACCOUNT_SERVER) == "OANDA_Global-Demo-1" &&
        AccountInfoInteger(ACCOUNT_TRADE_MODE) == ACCOUNT_TRADE_MODE_DEMO &&
        !(bool)MQLInfoInteger(MQL_TESTER) &&
        !(bool)TerminalInfoInteger(TERMINAL_TRADE_ALLOWED);
}

string TickJson(const MqlTick &tick)
{
    // Scientific decimal strings retain 17 significant digits independently of host JSON parsing.
    return "{\"time\":" + Native(tick.time) + ",\"time_msc\":" + (string)tick.time_msc +
        ",\"bid\":" + Q(DoubleToString(tick.bid, -16)) +
        ",\"ask\":" + Q(DoubleToString(tick.ask, -16)) +
        ",\"last\":" + Q(DoubleToString(tick.last, -16)) +
        ",\"volume\":" + Q((string)tick.volume) + ",\"flags\":" + (string)tick.flags +
        ",\"volume_real\":" + Q(DoubleToString(tick.volume_real, -16)) + "}";
}

string PropertyReading(ulong before, ulong after, bool ok, int error, string raw_value)
{
    return "{\"before_ms\":" + (string)before + ",\"after_ms\":" + (string)after +
        ",\"ok\":" + B(ok) + ",\"error\":" + (string)error + ",\"value\":" + (ok ? Q(raw_value) : "null") + "}";
}

string ReadDoubleProperty(ENUM_SYMBOL_INFO_DOUBLE property)
{
    double value = 0;
    ulong before = GetTickCount64();
    ResetLastError();
    bool ok = SymbolInfoDouble(_Symbol, property, value);
    int error = GetLastError();
    ulong after = GetTickCount64();
    return PropertyReading(before, after, ok, error, DoubleToString(value, -16));
}

string ReadIntegerProperty(ENUM_SYMBOL_INFO_INTEGER property)
{
    long value = 0;
    ulong before = GetTickCount64();
    ResetLastError();
    bool ok = SymbolInfoInteger(_Symbol, property, value);
    int error = GetLastError();
    ulong after = GetTickCount64();
    string raw = property == SYMBOL_TRADE_CALC_MODE ? EnumToString((ENUM_SYMBOL_CALC_MODE)value) : (string)value;
    return PropertyReading(before, after, ok, error, raw);
}

string ReadCurrency(bool account)
{
    string value = "";
    ulong before = GetTickCount64();
    ResetLastError();
    bool ok;
    if(account) { value = AccountInfoString(ACCOUNT_CURRENCY); ok = StringLen(value) > 0; }
    else ok = SymbolInfoString(_Symbol, SYMBOL_CURRENCY_PROFIT, value);
    int error = GetLastError();
    ulong after = GetTickCount64();
    return PropertyReading(before, after, ok, error, value);
}

string ReadMonetaryProperties()
{
    string data = "{\"version\":1";
    data += ",\"calculation_mode\":" + ReadIntegerProperty(SYMBOL_TRADE_CALC_MODE);
    data += ",\"contract_size\":" + ReadDoubleProperty(SYMBOL_TRADE_CONTRACT_SIZE);
    data += ",\"tick_value_profit\":" + ReadDoubleProperty(SYMBOL_TRADE_TICK_VALUE_PROFIT);
    data += ",\"tick_value_loss\":" + ReadDoubleProperty(SYMBOL_TRADE_TICK_VALUE_LOSS);
    data += ",\"profit_currency\":" + ReadCurrency(false);
    data += ",\"account_currency\":" + ReadCurrency(true);
    data += ",\"volume_min\":" + ReadDoubleProperty(SYMBOL_VOLUME_MIN);
    data += ",\"volume_max\":" + ReadDoubleProperty(SYMBOL_VOLUME_MAX);
    data += ",\"volume_step\":" + ReadDoubleProperty(SYMBOL_VOLUME_STEP);
    data += ",\"volume_limit\":" + ReadDoubleProperty(SYMBOL_VOLUME_LIMIT) + "}";
    return data;
}

string ReadExecutionProperties()
{
    string tick_size = ReadDoubleProperty(SYMBOL_TRADE_TICK_SIZE);
    string point = ReadDoubleProperty(SYMBOL_POINT);
    string stops_level = ReadIntegerProperty(SYMBOL_TRADE_STOPS_LEVEL);
    return "{\"tick_size\":" + tick_size + ",\"point\":" + point + ",\"stops_level\":" + stops_level +
        ",\"monetary\":" + ReadMonetaryProperties() + "}";
}

void Finish(string reason, bool success)
{
    if(finished) return;
    finished = true;
    if(!unattended) EventKillTimer();
    string response = "{\"schema\":\"moneyway.mt5-correlated-tick-response\",\"version\":1," +
        "\"nonce\":" + Q(active_nonce) + ",\"ready_token\":" + Q(ready_token) +
        ",\"request_sha256\":" + Q(request_hash) + ",\"source\":" + Identity() +
        ",\"context_sha256\":" + Q(context_hash) +
        ",\"outcome\":" + Q(success ? "captured" : "data_unavailable") + ",\"reason\":" + Q(reason) +
        ",\"event\":" + Q(success ? "OnTick" : "none") +
        ",\"started_ms\":" + (string)started_ms + ",\"armed_ms\":" + (string)armed_ms +
        ",\"handler_ms\":" + (string)handler_ms + ",\"finished_ms\":" + (string)GetTickCount64() +
        ",\"armed_callback_count\":" + (string)armed_callback_count +
        ",\"callback_count\":" + (string)callback_count + ",\"cached_callbacks\":" + (string)cached_callbacks +
        ",\"baseline\":" + (armed ? TickJson(baseline) : "null") +
        ",\"tick\":" + (success ? TickJson(captured) : "null") +
        ",\"tick_error\":" + (string)tick_error +
        ",\"lookup_event_identity\":\"unresolved_queued_event_and_latest_lookup\"," +
        "\"canonical_utc_conversion_authorized\":false" +
        (success ? ",\"execution_evidence\":" + execution_evidence : "") + "}";
    if(!Publish("response.json", response)) Print("Diagnostic response publication failed ", GetLastError());
    if(!unattended) ExpertRemove();
    if(unattended && session_lock != INVALID_HANDLE) { FileClose(session_lock); session_lock = INVALID_HANDLE; }
}

int BeginAttempt(string nonce)
{
    if(!HexNonce(nonce)) return INIT_PARAMETERS_INCORRECT;
    active_nonce = nonce;
    root = "MoneyWayCorrelatedTick\\" + nonce + "\\";
    // A previously published ready/request/response makes this nonce permanently ineligible for a restart.
    if(!TickNonceEligible(FileIsExist(root + "ready.json", FILE_COMMON), FileIsExist(root + "request.txt", FILE_COMMON),
        FileIsExist(root + "response.json", FILE_COMMON), FileIsExist(root + "cancel.txt", FILE_COMMON)))
        return INIT_FAILED;
    session_lock = FileOpen(root + "session.lock", FILE_READ | FILE_WRITE | FILE_BIN | FILE_COMMON);
    if(session_lock == INVALID_HANDLE) return INIT_FAILED;
    string offer, hash;
    if(!ReadText("offer.txt", offer, hash)) return INIT_FAILED;
    int end = StringLen(offer) - 1;
    if(end < 1 || StringGetCharacter(offer, end) != '\n') return INIT_FAILED;
    offer = StringSubstr(offer, 0, end);
    string lines[];
    if(StringSplit(offer, '\n', lines) != 4 || lines[0] != "moneyway.mt5-correlated-tick-offer/v1" ||
        lines[1] != nonce || lines[3] != "US100") return INIT_FAILED;
    long seconds = StringToInteger(lines[2]);
    if(seconds < 1 || seconds > 900 || (string)seconds != lines[2]) return INIT_PARAMETERS_INCORRECT;
    limit_ms = seconds * 1000;
    armed = false; finished = false; armed_ms = 0; handler_ms = 0;
    armed_callback_count = 0; cached_callbacks = 0; capture_limit_ms = 0; tick_error = 0;
    request_hash = ""; context_hash = ""; execution_evidence = "";
    started_ms = GetTickCount64();
    ready_token = (string)started_ms + "-" + (string)GetMicrosecondCount() + "-" + (string)ChartID();
    if(!SourceSafe()) { Finish("invalid_source_or_execution_enabled", false); return INIT_FAILED; }
    if(!TerminalInfoInteger(TERMINAL_CONNECTED)) { Finish("disconnected", false); return INIT_FAILED; }
    string ready = "{\"schema\":\"moneyway.mt5-correlated-tick-ready\",\"version\":1,\"nonce\":" +
        Q(nonce) + ",\"ready_token\":" + Q(ready_token) + ",\"offer_sha256\":" + Q(hash) +
        ",\"source\":" + Identity() + "}";
    if(!Publish("ready.json", ready)) return INIT_FAILED;
    return INIT_SUCCEEDED;
}

int OnInit()
{
    unattended = UnattendedWindowNonce != "";
    if(!unattended)
    {
        int status = BeginAttempt(SessionNonce);
        return status == INIT_SUCCEEDED && !EventSetMillisecondTimer(100) ? INIT_FAILED : status;
    }
    if(SessionNonce != "" || !HexNonce(UnattendedWindowNonce) || !SourceSafe()) return INIT_PARAMETERS_INCORRECT;
    window_root = "MoneyWayCorrelatedTick\\windows\\" + UnattendedWindowNonce + "\\";
    root = window_root;
    window_lock = FileOpen(root + "ea.lock", FILE_READ | FILE_WRITE | FILE_BIN | FILE_COMMON);
    if(window_lock == INVALID_HANDLE || FileIsExist(root + "window-ready.txt", FILE_COMMON) ||
        FileIsExist(root + "terminal-end.txt", FILE_COMMON) || FileIsExist(root + "stop.txt", FILE_COMMON)) return INIT_FAILED;
    string text, hash, lines[];
    if(!ReadText("window.txt", text, hash) || StringLen(text) < 2 || StringGetCharacter(text, StringLen(text) - 1) != '\n' ||
        StringSplit(StringSubstr(text, 0, StringLen(text) - 1), '\n', lines) != 7 ||
        lines[0] != "moneyway.mt5-correlated-tick-window/v1" || lines[1] != UnattendedWindowNonce ||
        !HexNonce(lines[2]) || lines[6] != "US100") return INIT_FAILED;
    window_from = StringToInteger(lines[3]); window_until = StringToInteger(lines[4]);
    long count = StringToInteger(lines[5]), current = (long)TimeGMT();
    window_login = AccountInfoInteger(ACCOUNT_LOGIN);
    if((string)window_from != lines[3] || (string)window_until != lines[4] || (string)count != lines[5] ||
        current >= window_until - 1 || current <= 0 || window_from <= 0 || window_until <= window_from ||
        window_until - window_from > 86400 || count < 1 || count > 32 || window_login <= 0) return INIT_FAILED;
    window_max = (int)count;
    window_plan_hash = lines[2];
    window_started_ms = GetTickCount64();
    // TimeGMT exposes whole seconds. Use the upper edge of its initial second for the lease.
    window_lease_ms = (window_until - current - 1) * 1000;
    if(!EventSetMillisecondTimer(100) || !Publish("window-ready.txt", hash)) return INIT_FAILED;
    finished = true;
    return INIT_SUCCEEDED;
}

void EndWindow(string reason, bool remove_ea)
{
    if(window_closed) return;
    window_closed = true;
    if(!finished && started_ms > 0) Finish(reason, false);
    root = window_root;
    if(!Publish("terminal-end.txt", reason + "\n" + (string)(long)TimeGMT() + "\n" + (string)GetTickCount64()))
        Print("Unattended diagnostic termination publication failed ", GetLastError());
    if(remove_ea) ExpertRemove();
}

bool WindowAllowsCapture()
{
    if(window_closed) return false;
    int state = TickWindowState((long)TimeGMT(), window_from, window_until,
        (long)(GetTickCount64() - window_started_ms), window_lease_ms);
    if(state == 2) { EndWindow("window_deadline", true); return false; }
    if(FileIsExist(window_root + "stop.txt", FILE_COMMON) || !SourceSafe() || AccountInfoInteger(ACCOUNT_LOGIN) != window_login)
    { EndWindow("window_cancelled_or_source_changed", true); return false; }
    if(state == 0) return false;
    if(!TerminalInfoInteger(TERMINAL_CONNECTED)) { EndWindow("window_disconnected", true); return false; }
    return true;
}

void PollWindow()
{
    if(window_index >= window_max) return;
    root = window_root;
    string name = StringFormat("attempt-%02d.txt", window_index + 1), text, hash, lines[];
    if(!window_run_verified)
    {
        if(!FileIsExist(root + "run.lock", FILE_COMMON)) return;
        if(!ReadText("run.lock", text, hash) || text != window_plan_hash + "\n")
        { EndWindow("window_run_claim_invalid", true); return; }
        window_run_verified = true;
    }
    if(!FileIsExist(root + name, FILE_COMMON)) return;
    if(!ReadText(name, text, hash) || StringLen(text) < 2 || StringGetCharacter(text, StringLen(text) - 1) != '\n' ||
        StringSplit(StringSubstr(text, 0, StringLen(text) - 1), '\n', lines) != 3)
    { EndWindow("window_invalid_or_replayed_attempt", true); return; }
    long from = StringToInteger(lines[1]), until = StringToInteger(lines[2]), now = (long)TimeGMT();
    if((string)from != lines[1] || (string)until != lines[2] || from < window_from || from < slot_until ||
        until > window_until || until <= from || until - from > 900 || now < from || now >= until - 1)
    { EndWindow("window_attempt_scope_invalid_or_expired", true); return; }
    slot_until = until;
    slot_started_ms = GetTickCount64();
    slot_lease_ms = (until - now - 1) * 1000;
    if(BeginAttempt(lines[0]) != INIT_SUCCEEDED)
    { EndWindow("window_invalid_or_replayed_attempt", true); return; }
    window_index++;
}

bool CheckSession()
{
    if(finished) return false;
    if(unattended && ((long)TimeGMT() >= slot_until || (long)(GetTickCount64() - slot_started_ms) >= slot_lease_ms))
    { Finish("authorized_attempt_deadline", false); return false; }
    int stop = TickStopReason(FileIsExist(root + "cancel.txt", FILE_COMMON), SourceSafe(),
        (bool)TerminalInfoInteger(TERMINAL_CONNECTED), (long)(GetTickCount64() - started_ms),
        limit_ms, armed, (long)(GetTickCount64() - armed_ms), capture_limit_ms);
    if(stop == 1) { Finish("cancelled", false); return false; }
    if(stop == 2) { Finish("session_timeout", false); return false; }
    if(stop == 3) { Finish("source_changed_or_execution_enabled", false); return false; }
    if(stop == 4) { Finish("disconnected", false); return false; }
    if(stop == 5)
    {
        Finish(cached_callbacks > 0 ? "cached_tick_only" : "no_tick", false);
        return false;
    }
    return true;
}

void OnTimer()
{
    if(unattended)
    {
        if(!WindowAllowsCapture()) return;
        if(finished) { PollWindow(); return; }
    }
    if(!CheckSession() || armed || !FileIsExist(root + "request.txt", FILE_COMMON)) return;
    string request;
    if(!ReadText("request.txt", request, request_hash)) { Finish("partial_request", false); return; }
    int end = StringLen(request) - 1;
    if(end < 1 || StringGetCharacter(request, end) != '\n') { Finish("partial_request", false); return; }
    request = StringSubstr(request, 0, end);
    string lines[];
    if(StringSplit(request, '\n', lines) != 5 || lines[0] != "moneyway.mt5-correlated-tick-request/v1" ||
        lines[1] != active_nonce || lines[2] != ready_token || lines[4] != "US100")
    { Finish("invalid_or_stale_request", false); return; }
    capture_limit_ms = StringToInteger(lines[3]);
    if(capture_limit_ms < 1 || capture_limit_ms > limit_ms || (string)capture_limit_ms != lines[3])
    { Finish("invalid_request_limit", false); return; }
    ResetLastError();
    bool ok = SymbolInfoTick(_Symbol, baseline);
    tick_error = GetLastError();
    if(!ok || tick_error != 0 || baseline.time_msc <= 0) { Finish("source_unavailable", false); return; }
    armed_callback_count = callback_count;
    armed_ms = GetTickCount64();
    armed = true;
}

void OnTick()
{
    callback_count++;
    if(unattended && (finished || !WindowAllowsCapture())) return;
    if(!CheckSession() || !armed) return;
    handler_ms = GetTickCount64();
    long account_at_start = AccountInfoInteger(ACCOUNT_LOGIN);
    string before = ReadExecutionProperties();
    ulong quote_before = GetTickCount64();
    ResetLastError();
    bool ok = SymbolInfoTick(_Symbol, captured);
    tick_error = GetLastError();
    ulong quote_after = GetTickCount64();
    if(!ok || tick_error != 0) { Finish("tick_lookup_failed", false); return; }
    // A queued callback and a cached latest lookup cannot qualify as a timestamp-progressing observation.
    if(!TickProgressed(armed, callback_count, armed_callback_count, captured.time_msc, baseline.time_msc))
    { cached_callbacks++; return; }
    string after = ReadExecutionProperties();
    if((unattended && !WindowAllowsCapture()) || !CheckSession()) return;
    if(account_at_start <= 0 || AccountInfoInteger(ACCOUNT_LOGIN) != account_at_start)
    { Finish("account_changed_or_unavailable", false); return; }
    execution_evidence = "{\"version\":1,\"read_method\":\"sequential_brackets\",\"quote_before_ms\":" +
        (string)quote_before + ",\"quote_after_ms\":" + (string)quote_after +
        ",\"spec_before\":" + before + ",\"spec_after\":" + after + "}";
    datetime current = TimeCurrent(), server = TimeTradeServer(), gmt = TimeGMT(), local = TimeLocal();
    ResetLastError();
    long m1 = 0;
    bool m1_ok = SeriesInfoInteger(_Symbol, PERIOD_M1, SERIES_LASTBAR_DATE, m1);
    int m1_error = GetLastError();
    string context = "{\"time_current\":" + Native(current) + ",\"time_trade_server\":" + Native(server) +
        ",\"time_gmt\":" + Native(gmt) + ",\"time_local\":" + Native(local) +
        ",\"m1_head\":" + (m1_ok ? Native((datetime)m1) : "null") +
        ",\"m1_error\":" + (string)m1_error + "}";
    if(!Publish("context.json", context)) { Finish("context_publication_failed", false); return; }
    string retained_context;
    if(!ReadText("context.json", retained_context, context_hash)) { Finish("context_hash_failed", false); return; }
    if(unattended && (!WindowAllowsCapture() || !CheckSession())) return;
    Finish("subsequent_ontick_timestamp_progressed", true);
}

void OnDeinit(const int reason)
{
    EventKillTimer();
    if(unattended && window_started_ms > 0) EndWindow("ea_removed", false);
    else if(!unattended && !finished && started_ms > 0) Finish("ea_removed", false);
    if(session_lock != INVALID_HANDLE) FileClose(session_lock);
    if(window_lock != INVALID_HANDLE) FileClose(window_lock);
}
