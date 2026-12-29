"""Operator-initiated V3 monitor. No provider connection or automatic retry."""
import json
import sys
import threading

import pipeline as p
import verify as v


def fresh(run, text, age):
    return text == f"{p.c.PLAN} {run} 8" and -500 <= age < 2500


def announce(done):
    ticket = p.ST/"armed.json"
    ready = p.BOX/"ready"
    announced = False
    while not done.wait(.1):
        if not ticket.exists() or not ready.exists():
            continue
        armed = json.loads(p.read(ticket))
        run = armed["run"]
        if armed["pin"] != v.PIN or (p.BOX/(run+".halt")).exists():
            return
        if (p.BOX/(run+".start")).exists():
            print("Inicio recibido. Espera al cierre de la verificacion. No repitas Start.")
            return
        if announced:
            continue
        try:
            age = p.c.now() - ready.stat().st_mtime_ns//1000000
            if fresh(run, p.c.marker(ready), age):
                print("\nMONITOR LISTO. En JForex4 Demo selecciona NQDirectionV2.")
                print("Local Run > Start UNA vez ahora. Sin Full Access. No cierres esta ventana.")
                print("El permiso vence en 20 minutos. Si hay error, no repitas.")
                announced = True
        except FileNotFoundError:
            continue


def main(args):
    p.check(args in ([], ["--check"]), "Arguments")
    p.check(not (p.ST/"armed.json").exists() and not (p.ROOT/"8.grant").exists(), "Attempt exists")
    p.verify(v.PIN)
    v.audit()
    if args:
        print("CHECK OK. Monitor inactivo.")
        return
    done = threading.Event()
    thread = threading.Thread(target=announce, args=(done,), daemon=True)
    thread.start()
    try:
        p.run("acquire", v.PIN)
    finally:
        done.set()
        thread.join()
    v.audit()
    p.run("qualify", v.PIN)
    v.audit()
    print("FIN VERIFICADO. Comunica el resultado a Codex. No repitas.")


if __name__ == "__main__":
    main(sys.argv[1:])
