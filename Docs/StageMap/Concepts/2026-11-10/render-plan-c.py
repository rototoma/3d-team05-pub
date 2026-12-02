"""잠든 숲 C안(뒤틀린 순환 숲) 평면도 렌더 + 배치 제약 검사.

실행: python -I render-plan-c.py [출력 폴더]
좌표: Unity X-Z 평면, 미터. 원점 = 중앙 포탈 자리, 북쪽 = +Z.
모든 수치는 제안값이다. 검사에 실패하면 이미지를 만들지 않고 실패 목록을 출력한다.
"""
import math
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFont

OUT_DIR = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))

# ---------------------------------------------------------------- 데이터
BOUNDARY = [(-34, -46), (34, -46), (46, -34), (46, 34), (34, 46), (-34, 46), (-46, 34), (-46, -34)]
PORTAL = (0, 0, 8)            # 중앙 비움 반경 [8m]
START = (0, -30, 6)           # 시작 지점 비움 반경 [6m]
GUARDIAN = (0, 26, 10)        # 수호자 전투 예약 공간 (고정 소환 아님)
LANDMARK = (9, 39, 3)         # 거대 고목

# id, x, z, 반경, 높이
PLATEAUS = [
    ("P1", -25, 8, 8.0, 2.2),
    ("P2", 25, 14, 7.0, 2.4),
    ("P3", -23, -22, 7.0, 2.0),
    ("P4", 22, -24, 8.0, 2.5),
    ("H1", -25, 31, 6.5, 4.5),
]
RAMP_WIDTH = 7.0
# 고원 id, 방향(도, +X=0, +Z=90), 길이, 연결 대상(None = 지면)
RAMPS = [
    ("P1", -45, 11, None), ("P1", 160, 9, None),   # P1은 지면 출구 2개 (H1이 막다른 곳이 되지 않게)
    ("P2", 180, 10, None), ("P2", -45, 10, None),
    ("P3", 0, 10, None), ("P3", 90, 11, None),
    ("P4", 135, 11, None), ("P4", 0, 11, None),
    ("H1", -90, 8.5, "P1"),           # 높은 고원은 한 방향 경사로 (기획서 5-3): H1 상부 ↔ P1 상부, 높이차 2.3m
]
STREAM = [(46, -11), (38, -10.5), (31, -9.5), (24, -8.5), (17, -7)]   # 얕은 개울: 폭 5m, 깊이 약 1m
STREAM_HALF = 2.5
BRIDGES = [(21, -8), (31, -9.5)]      # 폭 6m(X) × 길이 8m(Z), 개울을 남북으로 건넘 (B1 서쪽, B2 동쪽)
COMBAT_ROCKS = [(-14, 6), (14, -2), (-14, -12), (-3, 13)]
OUTER_ROCKS = [(-40, 24), (40, 26), (38, -34), (-38, -32), (-14, -41), (14, -41)]
ROCK_R = 1.8
CRYSTALS = [("C1", -12, 11), ("C2", 11, 6), ("C3", 8, -19)]
ALTARS = [("A1", -20, -26), ("A2", 28, 10)]      # 고원 P3, P2 상부의 바깥쪽
FOG = ("F", -35, -6, 5)
ROUTES = {
    # 서쪽: 시작 → P3 앞 → 안개 → P1 서쪽 경사로로 올라가 → P1 상부(H1 선택) → 남동 경사로로 내려와 C1 → 중앙
    "서쪽 루프": ("#7C6F98", [(-3, -26), (-14, -32), (-31, -30), (-38, -16), (-40, -3), (-40, 13), (-30, 11), (-24, 6), (-16, 0), (-12, -4), (-7, -3)]),
    "동쪽 루프": ("#B08A2E", [(3, -26), (8, -19), (13, -14), (21, -8), (19, 0), (11, 6), (12, 20), (5, 10)]),
    "북쪽 루프": ("#4E7F67", [(-10, 9), (-14, 20), (-12, 34), (0, 41), (12, 34), (16, 22), (13, 14)]),
}


# ---------------------------------------------------------------- 기하
def ramp_segment(r):
    pid, ang, run, _ = r
    p = next(p for p in PLATEAUS if p[0] == pid)
    dx, dz = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    sx, sz = p[1] + dx * p[3], p[2] + dz * p[3]
    return (sx, sz), (sx + dx * run, sz + dz * run)


def seg_point_dist(a, b, p):
    ax, az = a; bx, bz = b; px, pz = p
    vx, vz = bx - ax, bz - az
    L = vx * vx + vz * vz
    t = 0 if L == 0 else max(0, min(1, ((px - ax) * vx + (pz - az) * vz) / L))
    return math.hypot(ax + t * vx - px, az + t * vz - pz)


def seg_seg_dist(a, b, c, d):
    return min(seg_point_dist(a, b, c), seg_point_dist(a, b, d), seg_point_dist(c, d, a), seg_point_dist(c, d, b))


def boundary_margin(p):
    """팔각형 안쪽이면 양수(가장 가까운 변까지 거리)."""
    m = float("inf")
    n = len(BOUNDARY)
    for i in range(n):
        (x1, z1), (x2, z2) = BOUNDARY[i], BOUNDARY[(i + 1) % n]
        ex, ez = x2 - x1, z2 - z1
        nx, nz = ez, -ex          # 시계 반대 방향 꼭짓점 → 바깥 법선
        ln = math.hypot(nx, nz)
        m = min(m, -((p[0] - x1) * nx + (p[1] - z1) * nz) / ln)
    return m


# 모양: ("c", x, z, r) 원 / ("s", a, b, half) 굵은 선분
def shape_dist(s1, s2):
    if s1[0] == "c" and s2[0] == "c":
        return math.hypot(s1[1] - s2[1], s1[2] - s2[2]) - s1[3] - s2[3]
    if s1[0] == "s" and s2[0] == "c":
        s1, s2 = s2, s1
    if s1[0] == "c" and s2[0] == "s":
        return seg_point_dist(s2[1], s2[2], (s1[1], s1[2])) - s1[3] - s2[3]
    return seg_seg_dist(s1[1], s1[2], s2[1], s2[2]) - s1[3] - s2[3]


def polyline_shapes(points, half):
    return [("s", points[i], points[i + 1], half) for i in range(len(points) - 1)]


def build_objects():
    objs = []  # (kind, name, shapes)
    for p in PLATEAUS:
        objs.append(("plateau", p[0], [("c", p[1], p[2], p[3])]))
    for i, r in enumerate(RAMPS):
        a, b = ramp_segment(r)
        objs.append(("ramp", f"{r[0]}-ramp{i}", [("s", a, b, RAMP_WIDTH / 2)], r))
    objs.append(("stream", "stream", polyline_shapes(STREAM, STREAM_HALF)))
    for i, (x, z) in enumerate(BRIDGES):
        objs.append(("bridge", f"B{i + 1}", [("s", (x, z - 4), (x, z + 4), 3)]))
    for i, (x, z) in enumerate(COMBAT_ROCKS + OUTER_ROCKS):
        objs.append(("rock", f"R{i + 1}", [("c", x, z, ROCK_R)]))
    for c in CRYSTALS:
        objs.append(("crystal", c[0], [("c", c[1], c[2], 1.0)]))
    objs.append(("fog", "F", [("c", FOG[1], FOG[2], FOG[3])]))
    objs.append(("tree", "고목", [("c", LANDMARK[0], LANDMARK[1], LANDMARK[2])]))
    return objs


def check():
    errs = []
    objs = build_objects()

    def d(o1, o2):
        return min(shape_dist(a, b) for a in o1[2] for b in o2[2])

    portal = ("zone", "portal", [("c", PORTAL[0], PORTAL[1], PORTAL[2])])
    start = ("zone", "start", [("c", START[0], START[1], START[2])])
    guard = ("zone", "guardian", [("c", GUARDIAN[0], GUARDIAN[1], GUARDIAN[2])])
    for o in objs:
        if d(o, portal) < 0:
            errs.append(f"{o[1]} 이(가) 중앙 R8 침범")
        start_need = 4 if o[0] == "fog" else 0   # 암흑 안개는 시작에서 [10m] (반경 6 + 4)
        if d(o, start) < start_need:
            errs.append(f"{o[1]} 이(가) 시작 지점 보호 구역 침범")
        if o[0] in ("plateau", "ramp", "rock", "stream", "tree", "bridge") and d(o, guard) < 0:
            errs.append(f"{o[1]} 이(가) 수호자 공간 침범")
    # 경계
    for o in objs:
        if o[0] == "stream":
            continue  # 개울은 경계 밖으로 흘러나감
        for s in o[2]:
            pts = [(s[1], s[2], s[3])] if s[0] == "c" else [(s[1][0], s[1][1], s[3]), (s[2][0], s[2][1], s[3])]
            for x, z, r in pts:
                if boundary_margin((x, z)) < r:
                    errs.append(f"{o[1]} 이(가) 이동 경계 밖")
    # 서로 겹치면 안 되는 쌍
    blocking = {"plateau", "ramp", "rock", "stream", "bridge", "crystal", "tree", "fog"}
    allowed = set()
    for o in objs:
        if o[0] == "ramp":
            pid, _, _, link = o[3]
            allowed.add((o[1], pid))
            if link:
                allowed.add((o[1], link))
    # 다리는 개울 위에 놓인다
    for i in range(len(BRIDGES)):
        allowed.add((f"B{i + 1}", "stream"))
    # 수정·안개는 지형 위에 있어도 되는 대상이 아니므로 모두 검사, 단 안개는 바위·지형과 겹쳐도 됨(구역)
    soft = {("fog", "rock"), ("rock", "fog")}
    for i, o1 in enumerate(objs):
        for o2 in objs[i + 1:]:
            if o1[0] not in blocking or o2[0] not in blocking:
                continue
            if (o1[1], o2[1]) in allowed or (o2[1], o1[1]) in allowed:
                continue
            if (o1[0], o2[0]) in soft:
                continue
            margin = 0.5 if "rock" in (o1[0], o2[0]) else 0.0
            if d(o1, o2) < margin:
                errs.append(f"{o1[1]} ↔ {o2[1]} 겹침 ({d(o1, o2):.2f}m)")
    # 기믹 간격 [10m]
    gims = [(c[0], c[1], c[2]) for c in CRYSTALS] + [(a[0], a[1], a[2]) for a in ALTARS] + [(FOG[0], FOG[1], FOG[2])]
    for i, g1 in enumerate(gims):
        for g2 in gims[i + 1:]:
            dist = math.hypot(g1[1] - g2[1], g1[2] - g2[2])
            if dist < 10:
                errs.append(f"기믹 {g1[0]}–{g2[0]} 간격 {dist:.1f}m < 10m")
    # 제단은 고원 위
    for a in ALTARS:
        if not any(math.hypot(a[1] - p[1], a[2] - p[2]) <= p[3] - 1.4 for p in PLATEAUS):
            errs.append(f"제단 {a[0]} 이(가) 고원 위에 있지 않음")
    # 경사 각도
    slopes = []
    for r in RAMPS:
        p = next(p for p in PLATEAUS if p[0] == r[0])
        h = p[4] - (next(q for q in PLATEAUS if q[0] == r[3])[4] if r[3] else 0)
        ang = math.degrees(math.atan2(h, r[2]))
        slopes.append((r[0], r[3] or "지면", h, r[2], ang))
        if ang > 20:
            errs.append(f"{r[0]} 경사로 {ang:.1f}° > 20°")
    min_gim = min(math.hypot(g1[1] - g2[1], g1[2] - g2[2]) for i, g1 in enumerate(gims) for g2 in gims[i + 1:])
    return errs, slopes, min_gim


# ---------------------------------------------------------------- 렌더
SCALE = 9.6
OX, OY = 80 + 58 * SCALE, 150 + 58 * SCALE
FONT = "C:/Windows/Fonts/malgun.ttf"
FONT_B = "C:/Windows/Fonts/malgunbd.ttf"


def P(x, z):
    return (OX + x * SCALE, OY - z * SCALE)


def font(size, bold=False):
    return ImageFont.truetype(FONT_B if bold else FONT, size)


def center_text(g, text, x, z, size=20, color="#223D35", bold=False):
    px, py = P(x, z)
    g.text((px, py), text, font=font(size, bold), fill=color, anchor="mm")


def circle(g, x, z, r, fill=None, outline=None, width=2):
    (x0, y0), (x1, y1) = P(x - r, z + r), P(x + r, z - r)
    g.ellipse([x0, y0, x1, y1], fill=fill, outline=outline, width=width)


def dashed_circle(g, x, z, r, color, width=2, seg=36):
    for i in range(0, seg, 2):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        g.line([P(x + r * math.cos(a0), z + r * math.sin(a0)), P(x + r * math.cos(a1), z + r * math.sin(a1))], fill=color, width=width)


def thick_seg_poly(a, b, half):
    dx, dz = b[0] - a[0], b[1] - a[1]
    L = math.hypot(dx, dz)
    nx, nz = -dz / L * half, dx / L * half
    return [P(a[0] + nx, a[1] + nz), P(b[0] + nx, b[1] + nz), P(b[0] - nx, b[1] - nz), P(a[0] - nx, a[1] - nz)]


def organic(x, z, r, seed, wobble=0.09, n=40):
    rnd = random.Random(seed)
    phases = [rnd.uniform(0, 2 * math.pi) for _ in range(3)]
    pts = []
    for i in range(n):
        t = 2 * math.pi * i / n
        k = 1 + wobble * (math.sin(2 * t + phases[0]) * 0.6 + math.sin(3 * t + phases[1]) * 0.3 + math.sin(5 * t + phases[2]) * 0.1)
        pts.append(P(x + r * k * math.cos(t), z + r * k * math.sin(t)))
    return pts


def arrow_head(g, a, b, color, size=15, width=4):
    pa, pb = P(*a), P(*b)
    ang = math.atan2(pb[1] - pa[1], pb[0] - pa[0])
    g.line([pa, pb], fill=color, width=width)
    for s in (0.45, -0.45):
        g.line([pb, (pb[0] - size * math.cos(ang + s), pb[1] - size * math.sin(ang + s))], fill=color, width=width)


def dashed_polyline(g, pts, color, width=5, dash=14, gap=10):
    for i in range(len(pts) - 1):
        a, b = P(*pts[i]), P(*pts[i + 1])
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        t = 0.0
        while t < L:
            t2 = min(L, t + dash)
            g.line([(a[0] + (b[0] - a[0]) * t / L, a[1] + (b[1] - a[1]) * t / L), (a[0] + (b[0] - a[0]) * t2 / L, a[1] + (b[1] - a[1]) * t2 / L)], fill=color, width=width)
            t = t2 + gap


def render(slopes, min_gim):
    img = Image.new("RGB", (1780, 1440), "#F4F2E9")
    g = ImageDraw.Draw(img, "RGBA")
    g.text((65, 26), "제1구역 · 잠든 숲", font=font(38, True), fill="#203A32")
    g.text((1240, 34), "C안 · 뒤틀린 순환 숲", font=font(31, True), fill="#203A32")
    g.text((68, 83), "반개방형 순환 아레나 / 빛으로 모으고 어둠으로 터뜨리는 동선 (제안)", font=font(23), fill="#556C60")

    g.rectangle([P(-58, 58), P(58, -58)], fill="#C5D0C0")
    g.polygon([P(*v) for v in BOUNDARY], fill="#DAE2CE")
    for i in range(-40, 41, 10):
        g.line([P(i, -46), P(i, 46)], fill="#CAD3BE", width=1)
        g.line([P(-46, i), P(46, i)], fill="#CAD3BE", width=1)
        center_text(g, str(i), i, -49, 16, "#6F7F70")
    rnd = random.Random(504)
    for _ in range(180):
        x, z = rnd.uniform(-55, 55), rnd.uniform(-55, 55)
        if boundary_margin((x, z)) > -1:
            continue
        if (48 < z < 57 and abs(x) < 32) or (-58 < z < -52 and -46 < x < -20):
            continue  # 치수·축척 글자 자리 비움
        circle(g, x, z, 1.1 + rnd.random() * 1.2, "#547361", "#486555")

    # 전투 띠 (중앙 바깥 10~25m)
    dashed_circle(g, 0, 0, 25, "#9DB59A", 2, 60)

    # 개울
    for i in range(len(STREAM) - 1):
        g.polygon(thick_seg_poly(STREAM[i], STREAM[i + 1], STREAM_HALF + 0.4), fill="#6E8C86")
    for i in range(len(STREAM) - 1):
        g.polygon(thick_seg_poly(STREAM[i], STREAM[i + 1], STREAM_HALF), fill="#8FB3B0")
    for p in STREAM[1:-1]:
        circle(g, p[0], p[1], STREAM_HALF, "#8FB3B0")
    circle(g, STREAM[-1][0], STREAM[-1][1], STREAM_HALF, "#8FB3B0")
    center_text(g, "얕은 개울 (폭 5m · 깊이 ~1m)", 33, -14.5, 15, "#3E6460", True)

    # 수호자 공간
    circle(g, GUARDIAN[0], GUARDIAN[1], GUARDIAN[2], "#CFDDD0")
    dashed_circle(g, GUARDIAN[0], GUARDIAN[1], GUARDIAN[2], "#587E73", 3)
    center_text(g, "수호자 평지", GUARDIAN[0], GUARDIAN[1] + 1.2, 19, "#3D665A", True)
    center_text(g, "R 10m · 고정 소환 아님", GUARDIAN[0], GUARDIAN[1] - 1.6, 15, "#3D665A")

    # 루트
    for name, (color, pts) in ROUTES.items():
        dashed_polyline(g, pts, color, 5)
        arrow_head(g, pts[-2], pts[-1], color, 15, 5)

    # 고원 + 경사로
    for r in RAMPS:
        a, b = ramp_segment(r)
        g.polygon(thick_seg_poly(a, b, RAMP_WIDTH / 2), fill="#DCC89F", outline="#B39864")
        arrow_head(g, b, a, "#885A2C", 13, 4)
    for i, p in enumerate(PLATEAUS):
        high = p[0].startswith("H")
        g.polygon(organic(p[1], p[2], p[3], i + 7), fill="#7F9E76" if high else "#92AD85", outline="#3F5F3B" if high else "#54754F", width=4 if high else 3)
        g.polygon(organic(p[1], p[2], p[3] - 0.7, i + 7), fill="#94B386" if high else "#A9C095")
        center_text(g, p[0], p[1], p[2] + 1.6, 23, "#26472F", True)
        center_text(g, f"+{p[4]}m · R{p[3]:g}", p[1], p[2] - 0.9, 18, "#26472F")

    # 다리
    for i, (x, z) in enumerate(BRIDGES):
        g.rectangle([P(x - 3, z + 4), P(x + 3, z - 4)], fill="#A28059", outline="#5D503E", width=3)
        for j in range(-3, 4):
            g.line([P(x - 2.8, z + j), P(x + 2.8, z + j)], fill="#D7B78D", width=1)
        center_text(g, f"B{i + 1}", x, z, 17, "#FCF6E8", True)

    # 바위
    for x, z in COMBAT_ROCKS:
        circle(g, x, z, ROCK_R, "#6F786B", "#3F4A40", 3)
        center_text(g, "엄폐", x, z, 13, "#F1F3EC", True)
    for x, z in OUTER_ROCKS:
        circle(g, x, z, ROCK_R, "#8B9487", "#626D63")

    # 기믹
    circle(g, FOG[1], FOG[2], FOG[3], (188, 182, 202, 200))
    dashed_circle(g, FOG[1], FOG[2], FOG[3], "#81788F", 2)
    center_text(g, "암흑 안개", FOG[1], FOG[2] + 0.8, 16, "#594D69", True)
    center_text(g, "후퇴·은신", FOG[1], FOG[2] - 1.6, 14, "#594D69")
    for c in CRYSTALS:
        dashed_circle(g, c[1], c[2], 8, "#C9A43F", 2, 40)
        circle(g, c[1], c[2], 1.0, "#E3BF57", "#94752B")
        center_text(g, c[0], c[1], c[2], 14, "#4E421C", True)
    for a in ALTARS:
        circle(g, a[1], a[2], 1.4, "#79AFA2", "#3A6C62")
        center_text(g, a[0], a[1], a[2], 14, "#F7FAF5", True)

    # 고목
    circle(g, LANDMARK[0], LANDMARK[1], LANDMARK[2], "#54785D", "#36553D")
    circle(g, LANDMARK[0] - 1.5, LANDMARK[1] + 1, 1.4, "#6C8E68")
    center_text(g, "고목", LANDMARK[0], LANDMARK[1] - 0.7, 17, "#F2F5E9", True)

    # 중앙·시작
    circle(g, 0, 0, PORTAL[2], "#F4EAC8")
    dashed_circle(g, 0, 0, PORTAL[2], "#A98B49", 3)
    center_text(g, "중앙 공터", 0, 2.4, 22, "#735F32", True)
    center_text(g, "R 8m", 0, -0.4, 24, "#735F32", True)
    center_text(g, "포탈 생성 예정", 0, -3.0, 16, "#735F32")
    circle(g, START[0], START[1], START[2], "#D8E7ED")
    dashed_circle(g, START[0], START[1], START[2], "#517D91", 3)
    center_text(g, "START", START[0], START[1] + 1, 21, "#335D72", True)
    center_text(g, "R 6m", START[0], START[1] - 1.7, 18, "#335D72")
    arrow_head(g, (0, -27), (0, -22), "#426E85", 14, 4)

    g.line([P(*v) for v in BOUNDARY + [BOUNDARY[0]]], fill="#B77949", width=4)
    g.line([P(-46, 51), P(46, 51)], fill="#697B6A", width=2)
    center_text(g, "92m · 이동 영역 최대 폭", 0, 53.5, 21, "#526B57")
    g.text((1164, 178), "N", font=font(24, True), fill="#385745")
    arrow_head(g, (56, 46), (56, 52), "#385745", 12, 3)
    center_text(g, "10m GRID / X-Z", -33, -55, 17, "#526B57")

    # 오른쪽 설명
    y = 100
    def head(t):
        nonlocal y
        g.text((1240, y), t, font=font(24, True), fill="#27493C"); y += 40
    def line(t, color="#52665B"):
        nonlocal y
        g.text((1240, y), t, font=font(19), fill=color); y += 30
    def gap(n=14):
        nonlocal y
        y += n
    head("설계 의도")
    line("빛으로 모으고 → 어둠으로 터뜨리는 공간")
    line("중앙 R8 비움, 10~25m 띠에 엄폐 바위 4")
    line("수정: 적이 쫓아오며 지나가는 평지에")
    line("제단: 낮은 고원 위 (위험을 감수할 보상)")
    line("개울+다리: 지름길, 서쪽 끝으로 우회 가능")
    gap()
    head("고원 · 경사로 (폭 7m)")
    for pid, to, h, run, ang in slopes:
        line(f"{pid} → {to}  +{h:.1f}m / {run:g}m / {ang:.1f}°")
    line("고원 위·아래는 별개 전투 층 (근접 1.1m)")
    gap()
    head("루트")
    for name, (color, _) in ROUTES.items():
        g.line([(1240, y + 14), (1290, y + 14)], fill=color, width=5)
        g.text((1300, y), {"서쪽 루프": "서쪽: 안개 후퇴 · 무리 유도", "동쪽 루프": "동쪽: 수정 · 다리 · 원거리 압박", "북쪽 루프": "북쪽: 수호자 측면 회피"}[name], font=font(19), fill="#52665B")
        y += 30
    gap()
    head("A안 대비 변경")
    line("정사각 고원 6 → 원형 낮은 4 + 높은 1")
    line("좌우 대칭 → 동(개울·수정) / 서(안개·고원)")
    line("고목 (0,37) → (9,39)")
    line("다리: 평지 위 → 실제 개울 위")
    line("경사로 폭 6m → 7m")
    gap()
    head("공통 보호 구역 · 검사 통과")
    line("중앙 R8 · 시작 R6 · 수호자 R10 비움")
    line("연한 점선 원 = 주 교전 띠 (중앙에서 25m)")
    line(f"기믹 간 최소 {min_gim:.1f}m (기준 10m)")
    line("C 빛 수정 3 (점선 = 반경 8m) / A 제단 2")
    line("암흑 안개 1 / 바위 10 (엄폐 4 + 외곽 6)")

    g.line([P(63, -55), P(83, -55)], fill="#405D4B", width=4)
    center_text(g, "20m", 73, -52.5, 18, "#405D4B")
    g.text((65, 1330), "설계 초안 v0.2 (C안) · 모든 높이·폭·좌표는 제안값 · 좌표 기준: 중앙 (0,0), 위쪽 +Z", font=font(21), fill="#56695D")
    g.text((65, 1367), "근거: ChatGPT 레벨 디자인 분석(2026-11-10) + 상세기획서 1·5번 · 통행·카메라·NavMesh·스폰은 Unity에서 검증", font=font(21), fill="#56695D")
    path = os.path.join(OUT_DIR, "sleeping-woods-plan-c.png")
    img.save(path)
    return path


if __name__ == "__main__":
    errs, slopes, min_gim = check()
    if errs:
        print("배치 검사 실패:")
        for e in errs:
            print(" -", e)
        sys.exit(1)
    print(render(slopes, min_gim))
    print("배치 검사 통과: 경계·중앙·시작·수호자 보호, 지형 겹침, 기믹 간격, 제단 위치, 경사각")
