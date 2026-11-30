"""Windows lifecycle adapter for the existing, separately deployed session supervisor."""

import ctypes
from ctypes import wintypes as w
from datetime import date, datetime, timedelta, timezone
import json
import msvcrt
import os
from pathlib import Path
import subprocess


class _StartupInfo(ctypes.Structure):
    _fields_ = [
        ("cb", w.DWORD), ("reserved", w.LPWSTR), ("desktop", w.LPWSTR), ("title", w.LPWSTR),
        ("x", w.DWORD), ("y", w.DWORD), ("x_size", w.DWORD), ("y_size", w.DWORD),
        ("x_chars", w.DWORD), ("y_chars", w.DWORD), ("fill", w.DWORD), ("flags", w.DWORD),
        ("show", w.WORD), ("reserved_size", w.WORD), ("reserved_data", ctypes.c_void_p),
        ("stdin", w.HANDLE), ("stdout", w.HANDLE), ("stderr", w.HANDLE),
    ]


class _StartupInfoEx(ctypes.Structure):
    _fields_ = [("startup", _StartupInfo), ("attributes", ctypes.c_void_p)]


class _ProcessInfo(ctypes.Structure):
    _fields_ = [("process", w.HANDLE), ("thread", w.HANDLE), ("pid", w.DWORD), ("tid", w.DWORD)]


class _BasicLimits(ctypes.Structure):
    _fields_ = [
        ("process_time", ctypes.c_int64), ("job_time", ctypes.c_int64), ("flags", w.DWORD),
        ("min_working_set", ctypes.c_size_t), ("max_working_set", ctypes.c_size_t),
        ("active_process_limit", w.DWORD), ("affinity", ctypes.c_size_t),
        ("priority", w.DWORD), ("scheduling", w.DWORD),
    ]


class _ExtendedLimits(ctypes.Structure):
    _fields_ = [
        ("basic", _BasicLimits), ("io_counters", ctypes.c_uint64 * 6),
        ("process_memory", ctypes.c_size_t), ("job_memory", ctypes.c_size_t),
        ("peak_process_memory", ctypes.c_size_t), ("peak_job_memory", ctypes.c_size_t),
    ]


_k = ctypes.WinDLL("kernel32", use_last_error=True)


def _api(name, result, *parameters):
    method = getattr(_k, name)
    method.restype, method.argtypes = result, parameters
    return method


_create_job = _api("CreateJobObjectW", w.HANDLE, ctypes.c_void_p, w.LPCWSTR)
_set_job = _api("SetInformationJobObject", w.BOOL, w.HANDLE, ctypes.c_int, ctypes.c_void_p, w.DWORD)
_terminate_job = _api("TerminateJobObject", w.BOOL, w.HANDLE, w.UINT)
_close_handle = _api("CloseHandle", w.BOOL, w.HANDLE)
_initialize = _api("InitializeProcThreadAttributeList", w.BOOL, ctypes.c_void_p, w.DWORD, w.DWORD,
                   ctypes.POINTER(ctypes.c_size_t))
_attribute = _api("UpdateProcThreadAttribute", w.BOOL, ctypes.c_void_p, w.DWORD, ctypes.c_size_t,
                  ctypes.c_void_p, ctypes.c_size_t, ctypes.c_void_p, ctypes.c_void_p)
_delete = _api("DeleteProcThreadAttributeList", None, ctypes.c_void_p)
_create_process = _api("CreateProcessW", w.BOOL, w.LPCWSTR, w.LPWSTR, ctypes.c_void_p, ctypes.c_void_p,
                       w.BOOL, w.DWORD, ctypes.c_void_p, w.LPCWSTR, ctypes.POINTER(_StartupInfoEx),
                       ctypes.POINTER(_ProcessInfo))
_is_in_job = _api("IsProcessInJob", w.BOOL, w.HANDLE, w.HANDLE, ctypes.POINTER(w.BOOL))
_resume = _api("ResumeThread", w.DWORD, w.HANDLE)
_terminate_process = _api("TerminateProcess", w.BOOL, w.HANDLE, w.UINT)
_wait = _api("WaitForSingleObject", w.DWORD, w.HANDLE, w.DWORD)
_get_exit = _api("GetExitCodeProcess", w.BOOL, w.HANDLE, ctypes.POINTER(w.DWORD))

_KILL_ON_JOB_CLOSE = 0x2000
_EXTENDED_LIMIT_INFORMATION = 9
_HANDLE_LIST = 0x20002
_JOB_LIST = 0x2000D
_STARTF_USESTDHANDLES = 0x100
_EXTENDED_STARTUPINFO_PRESENT = 0x80000
_CREATE_SUSPENDED = 4
_WAIT_OBJECT = 0
_WAIT_TIMEOUT = 258
_FORCED_EXIT = 1


def _require(ok):
    if not ok:
        raise ctypes.WinError(ctypes.get_last_error())


def _new_job():
    handle = _create_job(None, None)  # Unnamed and non-inheritable.
    _require(handle)
    limits = _ExtendedLimits()
    limits.basic.flags = _KILL_ON_JOB_CLOSE
    try:
        _require(_set_job(handle, _EXTENDED_LIMIT_INFORMATION, ctypes.byref(limits), ctypes.sizeof(limits)))
        return handle
    except BaseException:
        _close_handle(handle)
        raise


def _start_process(job, args, child_handles, cwd):
    info = _ProcessInfo()
    size = ctypes.c_size_t()
    _initialize(None, 2, 0, ctypes.byref(size))
    _require(size.value)
    storage = ctypes.create_string_buffer(size.value)
    _require(_initialize(storage, 2, 0, ctypes.byref(size)))
    try:
        std_handles = (w.HANDLE * 3)(*child_handles)
        job_handles = (w.HANDLE * 1)(job)
        for key, handles in ((_HANDLE_LIST, std_handles), (_JOB_LIST, job_handles)):
            _require(_attribute(storage, 0, key, handles, ctypes.sizeof(handles), None, None))
        startup = _StartupInfoEx()
        startup.startup.cb = ctypes.sizeof(startup)
        startup.startup.flags = _STARTF_USESTDHANDLES
        startup.startup.stdin, startup.startup.stdout, startup.startup.stderr = child_handles
        startup.attributes = ctypes.addressof(storage)
        command = ctypes.create_unicode_buffer(subprocess.list2cmdline(args))
        flags = _EXTENDED_STARTUPINFO_PRESENT | subprocess.CREATE_NO_WINDOW | _CREATE_SUSPENDED
        _require(_create_process(args[0], command, None, None, True, flags, None, cwd,
                                 ctypes.byref(startup), ctypes.byref(info)))
    finally:
        _delete(storage)
    try:
        member = w.BOOL()
        _require(_is_in_job(info.process, job, ctypes.byref(member)))
        if not member.value:
            raise RuntimeError("Worker is not a member of its session Job Object")
        _require(_resume(info.thread) == 1)
        return info
    except BaseException:
        _terminate_process(info.process, _FORCED_EXIT)
        _close_handle(info.process)
        raise
    finally:
        _close_handle(info.thread)


class _ContainedWorker:
    def __init__(self, job, process, writer):
        self._job = job
        self._process = process.process
        self._writer = writer
        self.pid = process.pid
        self.returncode = None

    def wait(self, timeout):
        if self.returncode is not None:
            return self.returncode
        result = _wait(self._process, round(timeout * 1000))
        if result == _WAIT_TIMEOUT:
            raise subprocess.TimeoutExpired("scheduled observation Worker", timeout)
        _require(result == _WAIT_OBJECT)
        code = w.DWORD()
        _require(_get_exit(self._process, ctypes.byref(code)))
        self.returncode = code.value
        return self.returncode

    def poll(self):
        try:
            return self.wait(0)
        except subprocess.TimeoutExpired:
            return None

    def request_stop(self):
        if self._writer is not None:
            writer, self._writer = self._writer, None
            os.close(writer)

    def force_stop(self):
        _require(_terminate_job(self._job, _FORCED_EXIT))

    def close(self):
        try:
            self.request_stop()
        finally:
            try:
                if self._job is not None:
                    job, self._job = self._job, None
                    _require(_close_handle(job))
            finally:
                if self._process is not None:
                    process, self._process = self._process, None
                    _require(_close_handle(process))


def _launch(job, args, output, error, cwd):
    # The owner runs launch on the supervisor thread. Only these short-lived
    # stdio handles are inheritable. The control writer never enters the child.
    reader, writer = os.pipe()
    try:
        copies = []
        try:
            for fd in (reader, output.fileno(), error.fileno()):
                copy = os.dup(fd)
                copies.append(copy)
                os.set_inheritable(copy, True)
            info = _start_process(job, args, [msvcrt.get_osfhandle(fd) for fd in copies], cwd)
        finally:
            for fd in copies:
                os.close(fd)
            os.close(reader)
    except BaseException:
        os.close(writer)
        raise
    return _ContainedWorker(job, info, writer)


def _instant(value):
    instant = datetime.fromisoformat(value)
    if instant.tzinfo is None:
        raise ValueError("Session plan timestamp requires an explicit offset")
    return instant.astimezone(timezone.utc)


def session_deadline(plan):
    """Normalize the approved plan timestamps using its existing Bogota operating date."""
    if plan["zone"] != "America/Bogota":
        raise ValueError("Unsupported observation session timezone")
    operating_date = date.fromisoformat(plan["operatingDate"])
    bogota = timezone(timedelta(hours=-5))
    instants = tuple(_instant(plan[key]) for key in
                     ("preflight", "begin", "preparation", "evaluationCheckpoint", "cutoff"))
    if (any(instant.astimezone(bogota).date() != operating_date for instant in instants)
            or any(a >= b for a, b in zip(instants, instants[1:]))):
        raise ValueError("Inconsistent observation plan dates or ordering")
    return instants[-1]


def _session_end(path, deadline, exit_code):
    """Read the last complete, matching Worker row from this session's dedicated output."""
    try:
        with path.open("rb") as output:
            length = output.seek(0, os.SEEK_END)
            offset = max(0, length - 65536)
            output.seek(offset)
            payload = output.read(65536)
        if not payload.endswith(b"\n"):
            return None
        lines = payload.splitlines()
        if offset and len(lines) < 2:
            return None
        final = json.loads(lines[-1])
        if (final["schema"] == "moneyway.mt5-receipt-observation" and final["version"] == 1
                and final["type"] == "session_end" and final["exitCode"] == exit_code
                and isinstance(final["reason"], str) and bool(final["reason"])
                and _instant(final["deadlineUtc"]) == deadline
                and all(final[key] is False for key in
                        ("canonicalReady", "canonicalAdmissionPermitted", "operationalSignal"))):
            _instant(final["endedAtHostUtcCandidate"])
            return final
    except (OSError, ValueError, KeyError, IndexError, TypeError):
        pass
    return None


class ScheduledObservationWorker:
    """Own one observation Worker. The scheduled supervisor must host this object directly."""

    def __init__(self, args, plan, output, error, cwd, log):
        self._log = log
        self.session_end = None
        try:
            self.deadline = session_deadline(plan)
            executable = Path(args[0])
            self._output_path = Path(output.name)
            if (not executable.is_absolute() or not Path(cwd).is_absolute()
                    or tuple(args[2:4]) != ("mt5-receipt", "observe")
                    or not Path(args[1]).is_absolute() or not executable.is_file()
                    or not Path(args[1]).is_file() or not self._output_path.is_absolute()
                    or os.fstat(output.fileno()).st_size != 0
                    or any(arg in args[4:] for arg in ("--mode", "--deadline-utc", "--stop-on-stdin-eof"))):
                raise ValueError("Expected absolute paths, fresh output and unmodified receipt observation arguments")
            if datetime.now(timezone.utc) >= self.deadline:
                raise ValueError("Scheduled observation deadline already reached")
        except (KeyError, ValueError, IndexError, TypeError, OSError) as exc:
            self._record("scheduled_launch_rejected", errorType=type(exc).__name__)
            raise
        args = [*args, "--mode", "scheduled", "--deadline-utc",
                self.deadline.isoformat().replace("+00:00", "Z"), "--stop-on-stdin-eof", "true"]
        job = None
        stage = "job_initialization"
        try:
            job = _new_job()
            stage = "contained_process_creation"
            self._worker = _launch(job, args, output, error, str(cwd))
        except BaseException as exc:
            if job is not None:
                _close_handle(job)
            self._record("containment_initialization_failed", stage=stage, errorType=type(exc).__name__,
                         winError=getattr(exc, "winerror", None))
            raise
        try:
            self._record("worker_launched_contained", pid=self.pid, deadlineUtc=self.deadline.isoformat())
        except BaseException:
            self._worker.close()
            raise

    @property
    def pid(self):
        return self._worker.pid

    @property
    def returncode(self):
        return self._worker.returncode

    def poll(self):
        return self._worker.poll()

    def stop(self, requested_reason):
        """Signal EOF and allow at most five seconds, then forcibly contain the Worker."""
        forced = False
        code = None
        try:
            code = self.poll()
            if code is None:
                self._worker.request_stop()
                try:
                    code = self._worker.wait(5)
                except subprocess.TimeoutExpired:
                    forced = True
                    self._worker.force_stop()
                    code = self._worker.wait(5)
        finally:
            self._worker.close()
            if forced:
                self._record("worker_forced_exit_observed" if code is not None else "worker_forced_exit_unverified",
                             requestedReason=requested_reason, exitCode=code, finalization="incomplete_or_unverified")
        if not forced:
            self.session_end = _session_end(self._output_path, self.deadline, code)
            if self.session_end is None:
                self._record("worker_abnormal_or_incomplete_exit", requestedReason=requested_reason,
                             exitCode=code, finalization="incomplete_or_unverified")
            else:
                self._record("worker_exit_observed", requestedReason=requested_reason, exitCode=code,
                             workerReason=self.session_end["reason"], finalization="worker_session_end_observed")
        return code

    def _record(self, event, **fields):
        self._log({"event": event, "hostUtcCandidate": datetime.now(timezone.utc).isoformat(), **fields})
