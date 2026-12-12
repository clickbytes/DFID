#!/usr/bin/env python3
"""Regenerate the standalone depth-channel power figure with Matplotlib."""
from math import sqrt
from statistics import NormalDist
import xml.etree.ElementTree as ET

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.ticker import FixedLocator, FuncFormatter

from check_depth_channel_design import BUDGETS, MIXING, SIDES, DOC

NS = "http://www.w3.org/2000/svg"


def plot():
    matplotlib.rcParams.update({"svg.fonttype": "none", "svg.hashsalt": "dfid-depth-channel-v1",
                                "font.size": 11, "axes.spines.top": False, "axes.spines.right": False})
    figure, panels = plt.subplots(1, 2, sharey=True, figsize=(9.6, 4.9))
    figure.subplots_adjust(left=.1, right=.97, top=.79, bottom=.25, wspace=.15)
    figure.suptitle("Minimum depth contrast for 80% detection power", x=.10, y=.96, ha="left",
                    fontsize=17, weight="bold")
    figure.text(.10, .875, "Four synthetic depth channels · One prespecified comparison · 5% false-positive rate",
                fontsize=10)
    norm = NormalDist()
    multiplier = sqrt(2) * (norm.inv_cdf(.95) + norm.inv_cdf(.8))
    mixing = [i/100 for i in range(91)]
    styles = [("#005b8f", "-", "o"), ("#ac441a", "--", "s"), ("#156449", "-.", "^")]
    for panel, budget in zip(panels, BUDGETS):
        panel.set_title(f"Field budget {budget:,}", loc="left", fontsize=12, weight="bold")
        panel.set_yscale("log")
        panel.set_ylim(.016, 38)
        panel.set_xlim(0, .91)
        panel.axhspan(1, 38, color="#eaeef1")
        panel.axhline(1, color="#626d76", linewidth=.9)
        panel.grid(axis="y", alpha=.28)
        panel.set_xticks(MIXING)
        panel.set_xlabel("Mixing between depth channels")
        panel.yaxis.set_major_locator(FixedLocator([.02, .1, 1, 10]))
        panel.yaxis.set_major_formatter(FuncFormatter(lambda value, _: f"{value:g}"))
        for side, (color, line, marker) in zip(SIDES, styles):
            exposure = budget / (4*side**2) - .05
            sd = .02 * sqrt(.75/exposure + .25/exposure**2)
            minimum = multiplier * sd
            panel.plot(mixing, [minimum/(1-a) for a in mixing], line, color=color,
                       linewidth=2, marker=marker, markevery=[0,50,75,90], ms=5, label=f"{side}² detector")
    panels[0].set_ylabel("Minimum contrast (log scale)")
    figure.legend(*panels[0].get_legend_handles_labels(), loc="lower center",
                  bbox_to_anchor=(.5, .056), ncol=3, frameon=False)
    figure.text(.10, .027, "Shaded region exceeds the largest possible contrast of 1 in the bounded model.",
                fontsize=9)
    target = DOC.parent / "figures/depth-channel-power.svg"
    figure.savefig(target, format="svg", metadata={"Date": None})
    ET.register_namespace("", NS)
    ET.register_namespace("xlink", "http://www.w3.org/1999/xlink")
    tree = ET.parse(target)
    root = tree.getroot()
    root.set("role", "img")
    root.set("aria-labelledby", "figure-title figure-desc")
    ET.SubElement(root, f"{{{NS}}}title", id="figure-title").text = (
        "Minimum depth contrast for 80 percent detection power")
    ET.SubElement(root, f"{{{NS}}}desc", id="figure-desc").text = (
        "Two panels compare field budgets 1024 and 8192. At both budgets required contrast "
        "increases with mixing and with detector side. The entire 64 squared curve at "
        "budget 1024 lies above the feasible maximum of one. Numerical samples appear "
        "in the depth channel design document.")
    tree.write(target, encoding="utf-8", xml_declaration=True)


if __name__ == "__main__":
    plot()
