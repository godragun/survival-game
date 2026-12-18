from pathlib import Path

paths = [
    Path(r"C:\Users\VICTUS\Downloads\GAMORA Official Game Topic-Amended.pdf"),
    Path(r"C:\Users\VICTUS\Downloads\GAMORA Official Game Topic.pdf"),
]

for p in paths:
    print("====", p.name, "====")
    text = None
    try:
        import pypdf

        reader = pypdf.PdfReader(str(p))
        text = "\n".join((page.extract_text() or "") for page in reader.pages)
        print("used pypdf, pages", len(reader.pages))
    except Exception as e:
        print("pypdf failed", e)
        try:
            import PyPDF2

            reader = PyPDF2.PdfReader(open(p, "rb"))
            text = "\n".join((page.extract_text() or "") for page in reader.pages)
            print("used PyPDF2, pages", len(reader.pages))
        except Exception as e2:
            print("PyPDF2 failed", e2)
            try:
                from pdfminer.high_level import extract_text

                text = extract_text(str(p))
                print("used pdfminer")
            except Exception as e3:
                print("pdfminer failed", e3)

    if text:
        out = Path(r"C:\Users\VICTUS\Desktop\Gamoraa") / (
            p.stem.replace(" ", "_") + "_extract.txt"
        )
        out.write_text(text, encoding="utf-8", errors="replace")
        print("wrote", out, "chars", len(text))
        print(text[:5000])
        print("---TAIL---")
        print(text[-3000:])
    print()
