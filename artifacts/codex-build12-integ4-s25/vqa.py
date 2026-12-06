from PIL import Image, ImageDraw

from integrate import OUT, RUN, ownership, save, sha

ORDER = [(phase, lighting) for lighting in ("clear", "overcast") for phase in ("before", "after")]
WIDTH, HEIGHT = (236, 133)
SHEET_ROWS = 4


def main():
    source = RUN / "vqa"
    rows = []
    cases = [
        ("monki", "chase"), ("monki", "edge-north"), ("monki", "edge-east"),
        ("dk8-s8-jeroniki", "edge-north"), ("dk8-s8-jeroniki", "edge-east"),
        ("dk8-s8-jeroniki", "route-s0159"),
        ("bialystok-mickiewicza", "dw678-seam-dojlidy"),
        ("bialystok-mickiewicza", "dw678-ciolkowskiego"),
    ]
    for index, (tile, camera) in enumerate(cases):
        col = index % SHEET_ROWS
        if not col:
            sheet = Image.new("RGB", (960, 42 + SHEET_ROWS * (HEIGHT + 28)), "#182533")
            draw = ImageDraw.Draw(sheet)
            for x, (phase, lighting) in enumerate(ORDER):
                draw.text((6 + x * 239, 16), f"{phase} / High / {lighting}", fill="white")
        draw.text((6, 43 + col * (HEIGHT + 28)), f"{tile} / {camera}", fill="white")
        for x, (phase, lighting) in enumerate(ORDER):
            path = source / phase / tile / lighting / f"{camera}.png"
            image = Image.open(path).convert("RGB")
            rows.append(dict(tile=tile, phase=phase, lighting=lighting, camera=camera,
                             path=str(path), sha256=sha(path), width=image.width, height=image.height))
            image.thumbnail((WIDTH, HEIGHT), Image.Resampling.LANCZOS)
            sheet.paste(image, (6 + x * 239, 61 + col * (HEIGHT + 28)))
        if col == SHEET_ROWS - 1:
            sheet.save(OUT / f"vqa-high-{index // SHEET_ROWS + 1}.png")
    save("vqa-sha256.csv", rows)
    print("VQA PNG", len(rows))


if __name__ == "__main__":
    main()


