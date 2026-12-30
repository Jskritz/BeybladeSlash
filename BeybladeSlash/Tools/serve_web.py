"""Serves the web build to this computer and to phones on the same network.

    python Tools/serve_web.py              serves Builds/Web on port 8000
    python Tools/serve_web.py --local      this computer only

The build is gzip compressed, so those files are sent with the headers that let the browser unpack them.
"""
import argparse
import functools
import http.server
import pathlib
import socket

BUILD = pathlib.Path(__file__).resolve().parent.parent / "Builds" / "Web"

# The type of a compressed file is the type of what is inside it
TYPES = {".js": "application/javascript", ".wasm": "application/wasm", ".data": "application/octet-stream"}


class Handler(http.server.SimpleHTTPRequestHandler):
    def guess_type(self, path):
        inner = pathlib.Path(str(path).removesuffix(".gz")).suffix
        return TYPES.get(inner) or super().guess_type(path)

    def end_headers(self):
        if self.path.split("?")[0].endswith(".gz"):
            self.send_header("Content-Encoding", "gzip")
        # A new build keeps the same file names, so the browser must ask whether its copy is current
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()


def network_address():
    """This computer's address on the local network, or None without one."""
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as probe:
        try:
            # Picks the outgoing network card without sending anything
            probe.connect(("10.255.255.255", 1))
        except OSError:
            return None
        return probe.getsockname()[0]


def main():
    parser = argparse.ArgumentParser(description="Serve the web build.")
    parser.add_argument("--port", type=int, default=8000)
    parser.add_argument("--local", action="store_true", help="this computer only")
    options = parser.parse_args()

    if not (BUILD / "index.html").is_file():
        parser.exit(1, f"No web build in {BUILD}. In Unity, use Tools > Build Web.\n")

    host = "127.0.0.1" if options.local else "0.0.0.0"
    handler = functools.partial(Handler, directory=str(BUILD))
    with http.server.ThreadingHTTPServer((host, options.port), handler) as server:
        print(f"On this computer:  http://localhost:{options.port}")
        address = None if options.local else network_address()
        if address:
            print(f"On your phone:     http://{address}:{options.port}")
        print("Ctrl+C to stop.")
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass


if __name__ == "__main__":
    main()
