"""Ponte de controle do PC (Windows): screenshots + mouse/teclado via SendInput.

Uso:
  python Tools/pc-link/pc.py windows [filtro]
  python Tools/pc-link/pc.py active
  python Tools/pc-link/pc.py shot saida.png [--roi x,y,w,h] [--max 1400]
  python Tools/pc-link/pc.py focus "titulo"
  python Tools/pc-link/pc.py move x y
  python Tools/pc-link/pc.py click x y [--button left|right|middle] [--count 2]
  python Tools/pc-link/pc.py drag x1 y1 x2 y2 [--dur 400]
  python Tools/pc-link/pc.py scroll x y notches   (positivo = rolar para cima)
  python Tools/pc-link/pc.py key "ctrl+s"         (chord: teclas separadas por +)
  python Tools/pc-link/pc.py type "texto"
  python Tools/pc-link/pc.py pos                  (posicao atual do cursor)
"""
import ctypes
import ctypes.wintypes as wt
import sys
import time

user32 = ctypes.windll.user32
ctypes.windll.shcore.SetProcessDpiAwareness(2)

INPUT_MOUSE, INPUT_KEYBD = 0, 1
MOVE, LEFTDOWN, LEFTUP, RIGHTDOWN, RIGHTUP, MIDDLEDOWN, MIDDLEUP = 0x1, 0x2, 0x4, 0x8, 0x10, 0x20, 0x40
WHEEL, ABSOLUTE, VIRTUALDESK = 0x800, 0x8000, 0x4000
KEYUP, EXTENDED, UNICODE = 0x2, 0x1, 0x4

ULONG_PTR = ctypes.c_size_t


class MOUSEINPUT(ctypes.Structure):
    _fields_ = [("dx", wt.LONG), ("dy", wt.LONG), ("mouseData", wt.DWORD),
                ("dwFlags", wt.DWORD), ("time", wt.DWORD), ("dwExtraInfo", ULONG_PTR)]


class KEYBDINPUT(ctypes.Structure):
    _fields_ = [("wVk", wt.WORD), ("wScan", wt.WORD), ("dwFlags", wt.DWORD),
                ("time", wt.DWORD), ("dwExtraInfo", ULONG_PTR)]


class _U(ctypes.Union):
    _fields_ = [("mi", MOUSEINPUT), ("ki", KEYBDINPUT)]


class INPUT(ctypes.Structure):
    _anonymous_ = ("u",)
    _fields_ = [("type", wt.DWORD), ("u", _U)]


def _send(*inputs):
    arr = (INPUT * len(inputs))(*inputs)
    n = user32.SendInput(len(inputs), arr, ctypes.sizeof(INPUT))
    if n != len(inputs):
        raise OSError("SendInput enviou %d de %d" % (n, len(inputs)))


def _mouse(flags, dx=0, dy=0, data=0):
    return INPUT(type=INPUT_MOUSE, mi=MOUSEINPUT(dx, dy, data & 0xFFFFFFFF, flags, 0, 0))


def _key(vk, up=False, extended=False):
    scan = user32.MapVirtualKeyW(vk, 0)
    flags = (KEYUP if up else 0) | (EXTENDED if extended else 0)
    return INPUT(type=INPUT_KEYBD, ki=KEYBDINPUT(vk, scan, flags, 0, 0))


def _virtual_screen():
    x = user32.GetSystemMetrics(76)
    y = user32.GetSystemMetrics(77)
    w = user32.GetSystemMetrics(78)
    h = user32.GetSystemMetrics(79)
    return x, y, w, h


def _abs(x, y):
    vx, vy, vw, vh = _virtual_screen()
    nx = round((x - vx) * 65535 / max(1, vw - 1))
    ny = round((y - vy) * 65535 / max(1, vh - 1))
    return _mouse(MOVE | ABSOLUTE | VIRTUALDESK, nx, ny)


VK = {
    "ctrl": 0x11, "control": 0x11, "shift": 0x10, "alt": 0x12, "win": 0x5B,
    "enter": 0x0D, "return": 0x0D, "esc": 0x1B, "escape": 0x1B, "tab": 0x09,
    "space": 0x20, "backspace": 0x08, "bksp": 0x08, "delete": 0x2E, "del": 0x2E,
    "insert": 0x2D, "ins": 0x2D, "home": 0x24, "end": 0x23, "pgup": 0x21, "pgdn": 0x22,
    "up": 0x26, "down": 0x28, "left": 0x25, "right": 0x27,
    "capslock": 0x14, "printscreen": 0x2C, "pause": 0x13, "apps": 0x5D,
    "num0": 0x60, "num1": 0x61, "num2": 0x62, "num3": 0x63, "num4": 0x64,
    "num5": 0x65, "num6": 0x66, "num7": 0x67, "num8": 0x68, "num9": 0x69,
    "num*": 0x6A, "num+": 0x6B, "num-": 0x6D, "num.": 0x6E, "num/": 0x6F,
    ";": 0xBA, "=": 0xBB, ",": 0xBC, "-": 0xBD, ".": 0xBE, "/": 0xBF, "`": 0xC0,
    "[": 0xDB, "\\": 0xDC, "]": 0xDD, "'": 0xDE,
}
EXTENDED_KEYS = {0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2D, 0x2E, 0x5B, 0x5D,
                 0x6F, 0xA3, 0xA5}  # pgup/pgdn/end/home/setas/ins/del/win/apps/num/ rctrl/rlt


def vk_of(name):
    n = name.strip().lower()
    if n in VK:
        return VK[n]
    if len(n) == 1 and (n.isalnum() or n in " ;=,-./`[]\\'"):
        return ord(n.upper())
    if n.startswith("f") and n[1:].isdigit() and 1 <= int(n[1:]) <= 24:
        return 0x6F + int(n[1:])
    if n.startswith("vk:"):
        return int(n[3:], 16)
    raise SystemExit("tecla desconhecida: " + name)


def parse_chord(chain):
    keys = [vk_of(k) for k in chain.split("+") if k.strip()]
    if not keys:
        raise SystemExit("chord vazio")
    downs = [_key(vk, False, vk in EXTENDED_KEYS) for vk in keys]
    ups = [_key(vk, True, vk in EXTENDED_KEYS) for vk in reversed(keys)]
    return downs + ups


def tap(chord, hold=0.03):
    seq = parse_chord(chord)
    half = len(seq) // 2
    _send(*seq[:half])
    time.sleep(hold)
    _send(*seq[half:])


def type_text(text):
    for ch in text:
        code = ord(ch) & 0xFFFF
        down = INPUT(type=INPUT_KEYBD, ki=KEYBDINPUT(0, code, UNICODE, 0, 0))
        up = INPUT(type=INPUT_KEYBD, ki=KEYBDINPUT(0, code, UNICODE | KEYUP, 0, 0))
        _send(down, up)
        time.sleep(0.004)


def window_list():
    res = []
    proto = ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)

    def cb(hwnd, _):
        if not user32.IsWindowVisible(hwnd):
            return True
        n = user32.GetWindowTextLengthW(hwnd)
        if n <= 0:
            return True
        buf = ctypes.create_unicode_buffer(n + 1)
        user32.GetWindowTextW(hwnd, buf, n + 1)
        rect = wt.RECT()
        user32.GetWindowRect(hwnd, ctypes.byref(rect))
        pid = wt.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
        res.append({"hwnd": hwnd, "title": buf.value, "pid": pid.value,
                    "rect": (rect.left, rect.top, rect.right, rect.bottom)})
        return True

    user32.EnumWindows(proto(cb), 0)
    return res


def foreground():
    hwnd = user32.GetForegroundWindow()
    buf = ctypes.create_unicode_buffer(512)
    user32.GetWindowTextW(hwnd, buf, 512)
    pid = wt.DWORD()
    user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
    return hwnd, buf.value, pid.value


def cmd_windows(args):
    filt = args[0].lower() if args else None
    hwnd, title, pid = foreground()
    for w in window_list():
        if filt and filt not in w["title"].lower():
            continue
        mark = "*" if w["hwnd"] == hwnd else " "
        l, t, r, b = w["rect"]
        print("%s hwnd=%#x pid=%d rect=(%d,%d)-(%d,%d) size=%dx%d %s" % (
            mark, w["hwnd"], w["pid"], l, t, r, b, r - l, b - t, w["title"]))


def cmd_active(_):
    hwnd, title, pid = foreground()
    rect = wt.RECT()
    user32.GetWindowRect(hwnd, ctypes.byref(rect))
    print("hwnd=%#x pid=%d rect=(%d,%d)-(%d,%d) %s" % (
        hwnd, pid, rect.left, rect.top, rect.right, rect.bottom, title))


def cmd_focus(args):
    if not args:
        raise SystemExit("uso: focus <trecho do titulo>")
    pat = " ".join(args).lower()
    hwnd, title, pid = foreground()
    if pat in title.lower():
        print("ja em foco:", title)
        return
    match = [w for w in window_list() if pat in w["title"].lower()]
    if not match:
        raise SystemExit("janela nao encontrada: " + pat)
    w = match[0]
    if user32.IsIconic(w["hwnd"]):
        user32.ShowWindow(w["hwnd"], 9)
    fg_thread = user32.GetWindowThreadProcessId(user32.GetForegroundWindow(), None)
    cur_thread = ctypes.windll.kernel32.GetCurrentThreadId()
    user32.AttachThreadInput(cur_thread, fg_thread, True)
    user32.SetForegroundWindow(w["hwnd"])
    user32.BringWindowToTop(w["hwnd"])
    user32.AttachThreadInput(cur_thread, fg_thread, False)
    time.sleep(0.2)
    hwnd, title, pid = foreground()
    print("foco:", title)


def cmd_shot(args):
    from PIL import ImageGrab
    out = "screen.png"
    roi = None
    maxw = 1400
    i = 0
    while i < len(args):
        a = args[i]
        if a == "--roi":
            roi = tuple(int(v) for v in args[i + 1].split(","))
            i += 2
        elif a == "--max":
            maxw = int(args[i + 1])
            i += 2
        else:
            out = a
            i += 1
    im = ImageGrab.grab(all_screens=True)
    vx, vy, _, _ = _virtual_screen()
    if roi:
        x, y, w, h = roi
        im = im.crop((x - vx, y - vy, x - vx + w, y - vy + h))
    if maxw and im.width > maxw:
        im = im.resize((maxw, round(im.height * maxw / im.width)))
    if out.lower().endswith((".jpg", ".jpeg")):
        im.convert("RGB").save(out, quality=88)
    else:
        im.save(out)
    print("shot", im.size, "->", out)


def _parse_xy(args):
    return int(args[0]), int(args[1])


def cmd_move(args):
    x, y = _parse_xy(args)
    _send(_abs(x, y))


def cmd_click(args):
    x, y = _parse_xy(args)
    button, count = "left", 1
    i = 2
    while i < len(args):
        if args[i] == "--button":
            button = args[i + 1]
        elif args[i] == "--count":
            count = int(args[i + 1])
        i += 2
    down, up = {"left": (LEFTDOWN, LEFTUP), "right": (RIGHTDOWN, RIGHTUP),
                "middle": (MIDDLEDOWN, MIDDLEUP)}[button]
    _send(_abs(x, y))
    time.sleep(0.05)
    for _ in range(count):
        _send(_mouse(down), _mouse(up))
        time.sleep(0.06)


def cmd_drag(args):
    x1, y1, x2, y2 = (int(v) for v in args[:4])
    dur = 0.4
    if "--dur" in args:
        dur = int(args[args.index("--dur") + 1]) / 1000.0
    _send(_abs(x1, y1))
    time.sleep(0.05)
    _send(_mouse(LEFTDOWN))
    steps = max(4, int(dur / 0.02))
    for s in range(1, steps + 1):
        t = s / steps
        _send(_abs(round(x1 + (x2 - x1) * t), round(y1 + (y2 - y1) * t)))
        time.sleep(dur / steps)
    time.sleep(0.05)
    _send(_mouse(LEFTUP))


def cmd_scroll(args):
    x, y, notches = int(args[0]), int(args[1]), int(args[2])
    _send(_abs(x, y))
    time.sleep(0.05)
    step = 120
    rest = abs(notches)
    sign = 1 if notches > 0 else -1
    while rest > 0:
        n = min(rest, 3)
        _send(_mouse(WHEEL, 0, 0, (step * n * sign) & 0xFFFFFFFF))
        rest -= n
        time.sleep(0.05)


def cmd_key(args):
    tap("+".join(args) if len(args) > 1 else args[0])


def cmd_type(args):
    type_text(" ".join(args))


def cmd_pos(_):
    pt = wt.POINT()
    user32.GetCursorPos(ctypes.byref(pt))
    print(pt.x, pt.y)


CMDS = {"windows": cmd_windows, "active": cmd_active, "shot": cmd_shot, "focus": cmd_focus,
        "move": cmd_move, "click": cmd_click, "drag": cmd_drag, "scroll": cmd_scroll,
        "key": cmd_key, "type": cmd_type, "pos": cmd_pos}


def main():
    if len(sys.argv) < 2 or sys.argv[1] not in CMDS:
        print(__doc__)
        return 1
    CMDS[sys.argv[1]](sys.argv[2:])
    return 0


if __name__ == "__main__":
    sys.exit(main())
