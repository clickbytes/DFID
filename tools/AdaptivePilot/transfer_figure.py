"""Write the original F078 figure to stdout from the published interval table."""
import csv
from pathlib import Path
from xml.sax.saxutils import escape

DOCS = Path(__file__).resolve().parents[2] / "docs"
NAVY, MUTED, BLUE, GREEN, RUST = "#142e49", "#41596d", "#245d9b", "#006b59", "#a13d19"
SHIFTS = ["0", "0.0025", "0.005", "0.01", "0.02", "0.05"]


def read_data():
    with (DOCS / "evidence/transfer-v1/intervals.csv").open() as f:
        rows = list(csv.DictReader(f))
    rates = {}
    for r in rows:
        if r["metric"] in ("correctA", "correctB"):
            phase = int(r["phase"])
            key = phase // 11, (phase % 11 + 1) // 2
            rates.setdefault(key, []).append(tuple(float(r[s]) for s in ("lower", "rate", "upper")))
    for duration in range(2):
        for i in range(len(SHIFTS)):
            data = rates[duration, i]
            if len(data) != (12 if i == 0 else 24):
                raise ValueError("Incomplete transfer grid")
            yield duration, i, tuple(map(min, zip(*data, strict=True)))


def label(x, y, value, size=17, anchor="start", color=NAVY, weight=400):
    print(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-size="{size}" '
          f'font-weight="{weight}" fill="{color}">{escape(value)}</text>')


def marker(x, y, duration):
    if duration == 0:
        print(f'<circle cx="{x:.2f}" cy="{y}" r="5.5" fill="{BLUE}"/>')
    else:
        print(f'<path d="M{x:.2f} {y-7}l7 7-7 7-7-7z" fill="{GREEN}"/>')


def position(rate):
    return 156 + (rate-.4)*1130


def main():
    print("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 980 606" role="img" aria-labelledby="title description">
<title id="title">How much background drift can the schedule tolerate?</title>
<desc id="description">Minimum success for the synthetic RatePair comparison with 75 and 25 percent source fractions.
At 105 minutes, simultaneous lower bounds clear 80 percent for the four smallest tested residuals including 0.01.
At 0.02 both schedules fall short. At 90 minutes even zero residual is inconclusive. The F078 results table gives all values.</desc>
<rect width="980" height="606" rx="14" fill="#f7fafc"/>
<g font-family="DejaVu Sans,sans-serif">""")
    label(27, 40, "How much background drift can the schedule tolerate?", 27, weight=700)
    label(27, 71, "Synthetic RatePair comparison   ·   75% and 25% source fractions   ·   16,384 sessions per cell", color=MUTED)
    label(27, 116, "Residual", 17, weight=700)
    label(27, 139, "(line SD)", 16, color=MUTED)
    label(156, 116, "Lowest correct ranking rate", 19, weight=700)
    for d, (x, text, color) in enumerate([(804, "90 min", BLUE), (913, "105 min", GREEN)]):
        marker(x, 109, d)
        label(x, 139, text, 17, "middle", color, 700)
    for i, shift in enumerate(SHIFTS):
        y = 179 + i*58
        if i % 2 == 0:
            print(f'<rect x="16" y="{y-27}" width="948" height="54" rx="6" fill="#eaf1f7"/>')
        label(27, y+6, shift, 18)
    for tick in range(40, 91, 10):
        x = position(tick/100)
        color = RUST if tick == 80 else MUTED
        style = (f'stroke="{RUST}" stroke-width="2" stroke-dasharray="6 4"' if tick == 80
                 else 'stroke="#cbd8e1"')
        print(f'<path d="M{x:.2f} 151V497" {style}/>')
        label(f"{x:.2f}", 521, f"{tick}%", 16, "middle", color, 700 if tick == 80 else 400)
    label("608", 137, "80% target", 16, "middle", RUST, 700)
    for d, i, (low, rate, high) in read_data():
        color = (BLUE, GREEN)[d]
        y = 179 + i*58 + (-9 if d == 0 else 9)
        a, b = position(low), position(high)
        print(f'<path d="M{a:.2f} {y}H{b:.2f}M{a:.2f} {y-6}v12M{b:.2f} {y-6}v12" '
              f'stroke="{color}" stroke-width="2.5"/>')
        marker(position(rate), y, d)
        label((804, 913)[d], 185+i*58, f"{100*rate:.2f}%", 18, "middle", color, 700)
    label(27, 560, "Each mark shows the worst result across both candidate orders, background settings and drift signs.", 16, color=MUTED)
    label(27, 584, "Bars show simultaneous 95% intervals. Unknown counts as a miss. The study also checks true ties.", 16, color=MUTED)
    print("</g>\n</svg>")


if __name__ == "__main__":
    main()
