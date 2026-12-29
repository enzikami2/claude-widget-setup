"""Keeps the voice loaded so speech starts about a second sooner. This PC only (127.0.0.1); started by speak.py, stops after 40 quiet minutes.
It takes one line of text and gives back the sound. It cannot read, write or run anything."""
import io, json, socketserver, sys, threading, time, warnings, wave, os
import speak
PORT = 8771

def main():
    warnings.simplefilter("ignore")
    lock, used = threading.Lock(), [time.time()]
    class One(socketserver.StreamRequestHandler):
        timeout = 20
        def handle(self):
            for raw in self.rfile:
                used[0] = time.time()
                with lock:
                    b = io.BytesIO(); speak.write(b, json.loads(raw)[:2000], voice, cfg)
                self.wfile.write(len(b.getvalue()).to_bytes(4, "big") + b.getvalue()); self.wfile.flush()
    class Server(socketserver.ThreadingTCPServer):
        daemon_threads = True; allow_reuse_address = False
    try: s = Server(("127.0.0.1", PORT), One, bind_and_activate=True)
    except OSError: return                              # one is already running
    voice, cfg = speak.load()
    def rest():
        while time.time() - used[0] < 2400: time.sleep(20)
        os._exit(0)
    threading.Thread(target=rest, daemon=True).start(); s.serve_forever()

if __name__ == "__main__": main()
