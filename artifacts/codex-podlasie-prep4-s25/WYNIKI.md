# Podlasie 161–260 • codex-podlasie-prep4-s25

**99 ze 100 kart gotowych do prywatnego stagingu przed ingestem.** Zakres według katalogu karty4/zadania, bbox po ID z plan.csv. Wzmianka o 20 kaflach dotyczyła pierwszej partii.

## Pomiary i zmiany

- Rejestr Podlasia 160 → 260. W nowej partii 0 → 100 indeksów, 200 manifestów rastrów z SHA-256, 100 sources.authored.json. Rozszerzony PRG. Dla 252 główny powiat 2805, dodatkowy 2004 według PRG.
- Prywatny cache 0 → 485 plików, 18 520 833 521 B. GUGiK 227 ASC NMT 2025 PL-EVRF2007-NH 1 m, 224 TIFF orto RGB 2024 0,25 m, BDOT10k GPKG i LoD1/2 dla 11 powiatów w tym 2002 i 2003. OSM Geofabrik Podlaskie © OpenStreetMap contributors, ODbL. Kompletność OSM poza województwem UNVERIFIED.
- 99/100 pełnych mozaik NMT z buforem 32 m (4 464 769 węzłów na kartę), 100/100 pełnych masek orto (67 108 864 piksele na kartę). 218 poza PRG na 1 199 992 m², brakuje 3 730 035 węzłów NMT. Skorowidz orto ma lukę ok. 26 639 m² mimo pełnej maski. Przed dopuszczeniem ustalić granicę i źródła, powtórzyć audyt, uzupełnić OSM i przenieść zatwierdzony wiersz z blocked161-260.csv do coverage.csv.
- Dowody w cards.csv, coverage.csv, stage.csv, audit.log, full.log, pytest.log. 99 kontroli -CheckOnly OK, 218 odrzucona. Rejestr i cztery zestawy budżetowe 83/83. Bez kopiowania do Data/raw, zmian junctionów, ingestu, build_world, Unity i visual-qa/PNG. Nie zmieniano grafiki.
- Zmiany w tools/worldgen/regions.py, tests/gis/test_podlasie_registry.py, Data/Admin, Data/Plans/podlasie-s25, Data/Regions, Data/SourceManifests, scripts/stage-podlasie.ps1 i STATUS.md. Commity 28d6e9e49, 420aa3e84, adb3c9371.

## Przekazanie

Zachować cache w worktree prep4 do przekazania. W docelowym wtórnym worktree po integracji, z prywatnym katalogiem Data/raw, uruchomić dla wybranego kafla. Opcja -DetachDerived odpina lokalne dowiązanie derived. Nie zmieniać głównego junction na F.

    pwsh scripts/stage-podlasie.ps1 -Region podlaskie-103-098 -CacheRoot "C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep4-s25\artifacts\codex-podlasie-prep4-s25\cache" -DetachDerived

## Rezerwacja ADR

W docs/adr dwie pozycje 0546. Pierwszy wolny po nich 0547. Rezerwacja 0547–0646 w tabeli i CSV, bez pustych ADR. Lider powinien rozesłać mapowanie przed uruchomieniem kart.

| Karta | Region | ADR | Powiaty | NMT | Orto | Gotowość |
|---|---|---|---|---:|---:|---|
| 161 | podlaskie-103-098 | 0547 | 2002 | 4 | 4 | TAK |
| 162 | podlaskie-104-098 | 0548 | 2002 | 4 | 4 | TAK |
| 163 | podlaskie-105-098 | 0549 | 2002 | 4 | 4 | TAK |
| 164 | podlaskie-105-099 | 0550 | 2002 | 3 | 2 | TAK |
| 165 | podlaskie-106-099 | 0551 | 2002 | 4 | 4 | TAK |
| 166 | podlaskie-107-099 | 0552 | 2002 | 4 | 4 | TAK |
| 167 | podlaskie-108-099 | 0553 | 2002 | 4 | 4 | TAK |
| 168 | podlaskie-109-099 | 0554 | 2002 | 4 | 4 | TAK |
| 169 | podlaskie-110-099 | 0555 | 2002 | 4 | 4 | TAK |
| 170 | podlaskie-110-100 | 0556 | 2002 | 4 | 4 | TAK |
| 171 | podlaskie-111-100 | 0557 | 2002 | 4 | 4 | TAK |
| 172 | podlaskie-112-100 | 0558 | 2002 | 4 | 4 | TAK |
| 173 | podlaskie-113-100 | 0559 | 2002 | 4 | 4 | TAK |
| 174 | podlaskie-113-099 | 0560 | 2002 | 4 | 4 | TAK |
| 175 | podlaskie-114-099 | 0561 | 2002 | 4 | 4 | TAK |
| 176 | podlaskie-085-099 | 0562 | 2002 | 3 | 3 | TAK |
| 177 | podlaskie-115-099 | 0563 | 2002 | 4 | 4 | TAK |
| 178 | podlaskie-115-098 | 0564 | 2002 | 4 | 4 | TAK |
| 179 | podlaskie-116-098 | 0565 | 2002 | 4 | 4 | TAK |
| 180 | podlaskie-083-099 | 0566 | 2002 | 4 | 4 | TAK |
| 181 | podlaskie-083-100 | 0567 | 2002 | 5 | 3 | TAK |
| 182 | podlaskie-117-098 | 0568 | 2002 | 4 | 4 | TAK |
| 183 | podlaskie-082-100 | 0569 | 2002 | 4 | 3 | TAK |
| 184 | podlaskie-082-101 | 0570 | 2002 2008 | 4 | 4 | TAK |
| 185 | podlaskie-118-098 | 0571 | 2002 | 4 | 4 | TAK |
| 186 | podlaskie-081-101 | 0572 | 2002 | 4 | 4 | TAK |
| 187 | podlaskie-119-098 | 0573 | 2002 | 4 | 4 | TAK |
| 188 | podlaskie-119-099 | 0574 | 2002 | 4 | 4 | TAK |
| 189 | podlaskie-111-116 | 0575 | 2011 | 4 | 4 | TAK |
| 190 | podlaskie-112-116 | 0576 | 2011 | 4 | 4 | TAK |
| 191 | podlaskie-080-101 | 0577 | 2002 | 4 | 4 | TAK |
| 192 | podlaskie-120-099 | 0578 | 2002 | 4 | 4 | TAK |
| 193 | podlaskie-112-117 | 0579 | 2011 | 4 | 4 | TAK |
| 194 | podlaskie-079-101 | 0580 | 2002 | 2 | 2 | TAK |
| 195 | podlaskie-121-099 | 0581 | 2002 | 3 | 3 | TAK |
| 196 | podlaskie-079-102 | 0582 | 2002 2008 | 4 | 4 | TAK |
| 197 | podlaskie-097-121 | 0583 | 2011 | 4 | 4 | TAK |
| 198 | podlaskie-113-117 | 0584 | 2011 | 4 | 4 | TAK |
| 199 | podlaskie-078-101 | 0585 | 2002 2007 2014 | 3 | 2 | TAK |
| 200 | podlaskie-100-078 | 0586 | 2003 | 4 | 4 | TAK |
| 201 | podlaskie-099-078 | 0587 | 2003 | 4 | 4 | TAK |
| 202 | podlaskie-122-099 | 0588 | 2002 | 2 | 2 | TAK |
| 203 | podlaskie-078-102 | 0589 | 2008 2002 2007 | 4 | 4 | TAK |
| 204 | podlaskie-098-078 | 0590 | 2003 | 4 | 4 | TAK |
| 205 | podlaskie-097-078 | 0591 | 2003 | 4 | 4 | TAK |
| 206 | podlaskie-113-118 | 0592 | 2011 | 4 | 4 | TAK |
| 207 | podlaskie-096-078 | 0593 | 2003 | 4 | 4 | TAK |
| 208 | podlaskie-077-101 | 0594 | 2014 2007 2002 | 4 | 4 | TAK |
| 209 | podlaskie-113-119 | 0595 | 2011 | 4 | 4 | TAK |
| 210 | podlaskie-123-099 | 0596 | 2002 | 4 | 3 | TAK |
| 211 | podlaskie-123-100 | 0597 | 2002 | 4 | 4 | TAK |
| 212 | podlaskie-102-077 | 0598 | 2003 | 4 | 4 | TAK |
| 213 | podlaskie-103-077 | 0599 | 2003 | 4 | 4 | TAK |
| 214 | podlaskie-096-077 | 0600 | 2003 | 3 | 2 | TAK |
| 215 | podlaskie-095-077 | 0601 | 2003 | 4 | 4 | TAK |
| 216 | podlaskie-114-119 | 0602 | 2011 | 4 | 4 | TAK |
| 217 | podlaskie-094-077 | 0603 | 2003 | 4 | 4 | TAK |
| 218 | podlaskie-124-100 | 0604 | 2002 | 2 | 3 | BLOKADA PRG/NMT |
| 219 | podlaskie-076-101 | 0605 | 2007 | 4 | 4 | TAK |
| 220 | podlaskie-093-077 | 0606 | 2003 | 4 | 4 | TAK |
| 221 | podlaskie-103-076 | 0607 | 2003 | 4 | 4 | TAK |
| 222 | podlaskie-104-076 | 0608 | 2003 | 4 | 4 | TAK |
| 223 | podlaskie-092-077 | 0609 | 2003 | 4 | 4 | TAK |
| 224 | podlaskie-114-120 | 0610 | 2011 | 3 | 2 | TAK |
| 225 | podlaskie-090-077 | 0611 | 2003 | 4 | 4 | TAK |
| 226 | podlaskie-097-125 | 0612 | 2011 | 4 | 4 | TAK |
| 227 | podlaskie-114-121 | 0613 | 2011 | 4 | 4 | TAK |
| 228 | podlaskie-104-075 | 0614 | 2003 | 4 | 4 | TAK |
| 229 | podlaskie-108-114 | 0615 | 2011 | 3 | 2 | TAK |
| 230 | podlaskie-109-115 | 0616 | 2011 | 4 | 4 | TAK |
| 231 | podlaskie-110-115 | 0617 | 2011 | 4 | 4 | TAK |
| 232 | podlaskie-088-114 | 0618 | 2008 | 4 | 3 | TAK |
| 233 | podlaskie-112-114 | 0619 | 2011 | 4 | 4 | TAK |
| 234 | podlaskie-110-116 | 0620 | 2011 | 4 | 4 | TAK |
| 235 | podlaskie-087-114 | 0621 | 2008 | 4 | 4 | TAK |
| 236 | podlaskie-112-115 | 0622 | 2011 | 4 | 4 | TAK |
| 237 | podlaskie-103-080 | 0623 | 2003 | 4 | 4 | TAK |
| 238 | podlaskie-081-085 | 0624 | 2013 | 4 | 4 | TAK |
| 239 | podlaskie-081-086 | 0625 | 2013 | 4 | 4 | TAK |
| 240 | podlaskie-080-087 | 0626 | 2013 | 4 | 4 | TAK |
| 241 | podlaskie-079-087 | 0627 | 2013 | 4 | 4 | TAK |
| 242 | podlaskie-081-084 | 0628 | 2013 | 4 | 4 | TAK |
| 243 | podlaskie-072-087 | 0629 | 2014 | 4 | 4 | TAK |
| 244 | podlaskie-070-091 | 0630 | 2014 | 4 | 4 | TAK |
| 245 | podlaskie-078-124 | 0631 | 2004 | 4 | 4 | TAK |
| 246 | podlaskie-070-087 | 0632 | 2014 | 2 | 2 | TAK |
| 247 | podlaskie-076-123 | 0633 | 2004 | 4 | 4 | TAK |
| 248 | podlaskie-066-097 | 0634 | 2007 | 2 | 2 | TAK |
| 249 | podlaskie-075-124 | 0635 | 2004 | 4 | 4 | TAK |
| 250 | podlaskie-077-126 | 0636 | 2004 | 4 | 4 | TAK |
| 251 | podlaskie-091-135 | 0637 | 2001 | 4 | 4 | TAK |
| 252 | podlaskie-076-128 | 0638 | 2805 2004 | 4 | 4 | TAK |
| 253 | podlaskie-093-138 | 0639 | 2001 | 3 | 2 | TAK |
| 254 | podlaskie-092-138 | 0640 | 2001 | 2 | 2 | TAK |
| 255 | podlaskie-091-138 | 0641 | 2001 | 4 | 4 | TAK |
| 256 | podlaskie-094-061 | 0642 | 2010 | 2 | 2 | TAK |
| 257 | podlaskie-091-061 | 0643 | 2010 | 4 | 4 | TAK |
| 258 | podlaskie-094-060 | 0644 | 2010 | 4 | 4 | TAK |
| 259 | podlaskie-091-059 | 0645 | 2010 | 4 | 4 | TAK |
| 260 | podlaskie-112-112 | 0646 | 2011 | 3 | 3 | TAK |
