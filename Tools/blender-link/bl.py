"""Cliente de linha de comando para o addon BlenderMCP (socket local 9876).

Uso:
  python Tools/blender-link/bl.py ping
  python Tools/blender-link/bl.py scene
  python Tools/blender-link/bl.py exec "print(bpy.context.scene.frame_current)"
  python Tools/blender-link/bl.py file caminho/script.py
  python Tools/blender-link/bl.py shot caminho/saida.png [max_size]
"""
import json
import socket
import sys

HOST = "127.0.0.1"
PORT = 9876


def send(command, timeout=120):
    sock = socket.create_connection((HOST, PORT), timeout=10)
    try:
        sock.settimeout(timeout)
        sock.sendall(json.dumps(command).encode("utf-8"))
        data = b""
        while True:
            chunk = sock.recv(65536)
            if not chunk:
                break
            data += chunk
            try:
                return json.loads(data.decode("utf-8"))
            except (json.JSONDecodeError, UnicodeDecodeError):
                continue
    finally:
        sock.close()
    raise RuntimeError("sem resposta completa do Blender")


def main():
    args = sys.argv[1:]
    if not args:
        print(__doc__)
        return 1
    cmd = args[0]
    if cmd == "ping":
        print(json.dumps(send({"type": "ping", "params": {}}), ensure_ascii=False))
    elif cmd == "scene":
        r = send({"type": "get_scene_info", "params": {}})
        print(json.dumps(r, ensure_ascii=False, indent=1))
    elif cmd == "exec":
        code = args[1] if len(args) > 1 else sys.stdin.read()
        r = send({"type": "execute_code", "params": {"code": code}})
        if r.get("status") == "success":
            out = r.get("result", {}).get("result", "")
            print(out, end="" if out.endswith("\n") or not out else "\n")
        else:
            print("ERRO:", r.get("message", r), file=sys.stderr)
            return 2
    elif cmd == "file":
        code = open(args[1], "r", encoding="utf-8").read()
        r = send({"type": "execute_code", "params": {"code": code}}, timeout=600)
        if r.get("status") == "success":
            out = r.get("result", {}).get("result", "")
            print(out, end="" if out.endswith("\n") or not out else "\n")
        else:
            print("ERRO:", r.get("message", r), file=sys.stderr)
            return 2
    elif cmd == "shot":
        path = args[1]
        size = int(args[2]) if len(args) > 2 else 800
        r = send({"type": "get_viewport_screenshot", "params": {"filepath": path, "max_size": size}})
        print(json.dumps(r, ensure_ascii=False))
    else:
        print("comando desconhecido:", cmd)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
