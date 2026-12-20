# KTL etap 3, partia 022

Eksport wstrzymany przed zapisem. Baza 1f5707047a nie zawiera końcowych zmian codex-etap3-plan-s25 (31c5b6f86e) i codex-ktl-q4-08-s25 (887849e9c2). Merge 0a53c81d20 dotyczy wcześniejszego planu. Jest schema.decode, brak check_offline.py, eksportery różnią się.

Kontrola --check trwała 36,810 s (kod 1). Ze 100 ID gotowy jest tylko podlaskie-095-095. 99 BLOCKED z braku NMT, w tym 72 także bez BDOT.
Próbki z zadania (ziarno 20261219+22) podlaskie-094-145 i podlaskie-094-156 BLOCKED przez NMT i BDOT, podlaskie-095-120 BLOCKED przez NMT. Brak pliku zastępczego podlaskie-095-095.ktl na F: do dekodowania.

OK eksportu 0, nowych plików 0, zapisano 0 B. Min/max, SHA-256 KTL i czas eksportu nie dotyczą. Bez zmian manifest.json i last-run.json. Bez Unity i build_world.
Testy budżetowe 77/77 w 125,95 s. Zmieniono STATUS.md, dodano raport. Lokalne dowody tiles.txt, check.log, blocked.log, time.txt i pytest.log w katalogu raportu.
SHA-256 tiles.txt 7AD435908A22990D0C7844794D2604FF329D9B21FD92A795B0C5DA82F888823B
SHA-256 blocked.log 3191C10639F63D2D5FDBB07A0D01C8687D3891853C78E0CEBAEF7A63378003DB

Lider powinien zapewnić bazę z obiema zmianami, ponowić eksport i sprawdzić dostępne OK przez check_offline.py.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ktl/export_batch.py --list-file artifacts/codex-ktl-eksport-022-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie

## Braki według kafla

BLOCKED podlaskie-094-135 nmt:N-34-83-C-a-1-1,N-34-83-C-a-1-2,N-34-83-C-a-1-3,N-34-83-C-a-1-4,bdot:2001

BLOCKED podlaskie-094-136 nmt:N-34-83-A-c-3-3,N-34-83-A-c-3-4,N-34-83-C-a-1-1,N-34-83-C-a-1-2,bdot:2001

BLOCKED podlaskie-094-139 nmt:N-34-83-A-c-1-3,N-34-83-A-c-1-4,N-34-83-A-c-3-1,N-34-83-A-c-3-2,bdot:2001

BLOCKED podlaskie-094-140 nmt:N-34-83-A-c-1-1,N-34-83-A-c-1-2,N-34-83-A-c-1-3,N-34-83-A-c-1-4,bdot:2001

BLOCKED podlaskie-094-141 nmt:N-34-83-A-a-3-4,N-34-83-A-a-4-3,N-34-83-A-c-1-2,bdot:2001

BLOCKED podlaskie-094-142 nmt:N-34-83-A-a-3-2,N-34-83-A-a-3-4,N-34-83-A-a-4-1,N-34-83-A-a-4-3,bdot:2001

BLOCKED podlaskie-094-143 nmt:N-34-83-A-a-1-4,N-34-83-A-a-2-3,N-34-83-A-a-3-2,N-34-83-A-a-4-1,bdot:2001

BLOCKED podlaskie-094-144 nmt:N-34-83-A-a-1-2,N-34-83-A-a-1-4,N-34-83-A-a-2-1,N-34-83-A-a-2-3,bdot:2001

BLOCKED podlaskie-094-145 nmt:N-34-71-C-c-3-4,N-34-71-C-c-4-3,N-34-83-A-a-1-2,N-34-83-A-a-2-1,bdot:2001

BLOCKED podlaskie-094-146 nmt:N-34-71-C-c-3-4,N-34-71-C-c-4-3,bdot:2001,2012

BLOCKED podlaskie-094-147 nmt:N-34-71-C-c-3-2,N-34-71-C-c-3-4,N-34-71-C-c-4-1,N-34-71-C-c-4-3,bdot:2012

BLOCKED podlaskie-094-148 nmt:N-34-71-C-c-1-4,N-34-71-C-c-2-3,N-34-71-C-c-3-2,N-34-71-C-c-4-1,bdot:2012

BLOCKED podlaskie-094-149 nmt:N-34-71-C-c-1-2,N-34-71-C-c-1-4,N-34-71-C-c-2-1,N-34-71-C-c-2-3,bdot:2012

BLOCKED podlaskie-094-150 nmt:N-34-71-C-a-3-4,N-34-71-C-a-4-3,N-34-71-C-c-1-2,N-34-71-C-c-2-1,bdot:2012

BLOCKED podlaskie-094-151 nmt:N-34-71-C-a-3-2,N-34-71-C-a-3-4,N-34-71-C-a-4-1,N-34-71-C-a-4-3,bdot:2012

BLOCKED podlaskie-094-152 nmt:N-34-71-C-a-1-4,N-34-71-C-a-2-3,N-34-71-C-a-3-2,N-34-71-C-a-4-1,bdot:2012,2009

BLOCKED podlaskie-094-153 nmt:N-34-71-C-a-1-2,N-34-71-C-a-1-4,N-34-71-C-a-2-1,N-34-71-C-a-2-3,bdot:2012,2009

BLOCKED podlaskie-094-154 nmt:N-34-71-C-a-1-2,N-34-71-C-a-2-1,bdot:2012

BLOCKED podlaskie-094-155 nmt:N-34-71-A-c-3-4,N-34-71-A-c-4-3,N-34-71-C-a-1-2,N-34-71-C-a-2-1,bdot:2012

BLOCKED podlaskie-094-156 nmt:N-34-71-A-c-3-2,N-34-71-A-c-3-4,N-34-71-A-c-4-1,N-34-71-A-c-4-3,bdot:2012

BLOCKED podlaskie-094-157 nmt:N-34-71-A-c-1-4,N-34-71-A-c-2-3,N-34-71-A-c-3-2,N-34-71-A-c-4-1,bdot:2012

BLOCKED podlaskie-094-161 nmt:N-34-71-A-a-2-3,N-34-71-A-a-2-4,N-34-71-A-a-4-1,N-34-71-A-a-4-2,bdot:2012

BLOCKED podlaskie-094-162 nmt:N-34-71-A-a-2-1,N-34-71-A-a-2-3,N-34-71-A-a-2-4,bdot:2012

BLOCKED podlaskie-095-057 nmt:N-34-130-D-d-1-4,N-34-130-D-d-2-3,N-34-130-D-d-3-2,N-34-130-D-d-4-1,bdot:2010,1410

BLOCKED podlaskie-095-058 nmt:N-34-130-D-d-1-2,N-34-130-D-d-1-4,N-34-130-D-d-2-1,N-34-130-D-d-2-3,bdot:2010

BLOCKED podlaskie-095-059 nmt:N-34-130-D-b-3-4,N-34-130-D-b-4-3,N-34-130-D-d-1-2,N-34-130-D-d-2-1,bdot:2010

BLOCKED podlaskie-095-060 nmt:N-34-130-D-b-3-2,N-34-130-D-b-3-4,N-34-130-D-b-4-1,N-34-130-D-b-4-3,bdot:2010

BLOCKED podlaskie-095-061 nmt:N-34-130-D-b-3-2,N-34-130-D-b-4-1,bdot:2010

BLOCKED podlaskie-095-062 nmt:N-34-130-D-b-1-4,N-34-130-D-b-2-3,N-34-130-D-b-3-2,N-34-130-D-b-4-1,bdot:2010

BLOCKED podlaskie-095-063 nmt:N-34-130-D-b-1-2,N-34-130-D-b-1-4,N-34-130-D-b-2-1,N-34-130-D-b-2-3,bdot:2010

BLOCKED podlaskie-095-064 nmt:N-34-130-B-d-3-4,N-34-130-B-d-4-3,N-34-130-D-b-1-2,N-34-130-D-b-2-1,bdot:2010

BLOCKED podlaskie-095-065 nmt:N-34-130-B-d-3-2,N-34-130-B-d-3-4,N-34-130-B-d-4-1,N-34-130-B-d-4-3,bdot:2010

BLOCKED podlaskie-095-068 nmt:N-34-130-B-b-4-3,N-34-130-B-b-4-4,N-34-130-B-d-1-2,N-34-130-B-d-2-1,bdot:2010

BLOCKED podlaskie-095-070 nmt:N-34-130-B-b-4-1,N-34-130-B-b-4-2,N-34-130-B-b-4-3,N-34-130-B-b-4-4,bdot:2003

BLOCKED podlaskie-095-071 nmt:N-34-130-B-b-2-3,N-34-130-B-b-2-4,N-34-130-B-b-4-1,N-34-130-B-b-4-2,bdot:2003

BLOCKED podlaskie-095-072 nmt:N-34-130-B-b-2-1,N-34-130-B-b-2-2,N-34-130-B-b-2-3,N-34-130-B-b-2-4,bdot:2003

BLOCKED podlaskie-095-073 nmt:N-34-118-D-d-4-3,N-34-118-D-d-4-4,N-34-130-B-b-2-1,N-34-130-B-b-2-2,bdot:2003

BLOCKED podlaskie-095-074 nmt:N-34-118-D-d-4-1,N-34-118-D-d-4-2,N-34-118-D-d-4-3,N-34-118-D-d-4-4,bdot:2003

BLOCKED podlaskie-095-075 nmt:N-34-118-D-d-2-3,N-34-118-D-d-2-4,N-34-118-D-d-4-1,N-34-118-D-d-4-2,bdot:2003

BLOCKED podlaskie-095-076 nmt:N-34-118-D-d-2-1,N-34-118-D-d-2-2,N-34-118-D-d-2-3,N-34-118-D-d-2-4,bdot:2003

BLOCKED podlaskie-095-078 nmt:N-34-118-D-b-4-3,N-34-118-D-b-4-4,N-34-118-D-d-2-2,bdot:2003

BLOCKED podlaskie-095-079 nmt:N-34-118-D-b-4-1,N-34-118-D-b-4-2,N-34-118-D-b-4-3,N-34-118-D-b-4-4,bdot:2003

BLOCKED podlaskie-095-080 nmt:N-34-118-D-b-2-3,N-34-118-D-b-2-4,N-34-118-D-b-4-1,N-34-118-D-b-4-2,bdot:2003

BLOCKED podlaskie-095-081 nmt:N-34-118-D-b-2-1,N-34-118-D-b-2-2,N-34-118-D-b-2-3,N-34-118-D-b-2-4,bdot:2003

BLOCKED podlaskie-095-082 nmt:N-34-118-B-d-4-3,N-34-118-B-d-4-4,N-34-118-D-b-2-1,N-34-118-D-b-2-2,bdot:2003

BLOCKED podlaskie-095-083 nmt:N-34-118-B-d-4-1,N-34-118-B-d-4-2,N-34-118-B-d-4-3,N-34-118-B-d-4-4,bdot:2003

BLOCKED podlaskie-095-084 nmt:N-34-118-B-d-2-3,N-34-118-B-d-2-4,N-34-118-B-d-4-1,N-34-118-B-d-4-2,bdot:2003

BLOCKED podlaskie-095-085 nmt:N-34-118-B-d-2-1,N-34-118-B-d-2-2,N-34-118-B-d-2-3,N-34-118-B-d-2-4,bdot:2003

BLOCKED podlaskie-095-086 nmt:N-34-118-B-d-2-1,N-34-118-B-d-2-2,bdot:2003

BLOCKED podlaskie-095-087 nmt:N-34-118-B-b-4-4,N-34-118-B-d-2-2,N-34-119-A-a-3-3,bdot:2003

BLOCKED podlaskie-095-088 nmt:N-34-118-B-b-4-2,N-34-118-B-b-4-4,N-34-119-A-a-3-1,N-34-119-A-a-3-3

BLOCKED podlaskie-095-089 nmt:N-34-118-B-b-2-4,N-34-118-B-b-4-2,N-34-119-A-a-1-3,N-34-119-A-a-3-1

BLOCKED podlaskie-095-090 nmt:N-34-118-B-b-2-2,N-34-118-B-b-2-4,N-34-119-A-a-1-1,N-34-119-A-a-1-3

BLOCKED podlaskie-095-091 nmt:N-34-106-D-d-4-4,N-34-107-C-c-3-3,N-34-118-B-b-2-2,N-34-119-A-a-1-1

BLOCKED podlaskie-095-092 nmt:N-34-106-D-d-4-2,N-34-106-D-d-4-4,N-34-107-C-c-3-1,N-34-107-C-c-3-3

BLOCKED podlaskie-095-093 nmt:N-34-106-D-d-4-2,N-34-107-C-c-3-1

BLOCKED podlaskie-095-096 nmt:N-34-106-D-b-4-4,N-34-107-C-a-3-3

BLOCKED podlaskie-095-097 nmt:N-34-106-D-b-4-2,N-34-106-D-b-4-4,N-34-107-C-a-3-1,N-34-107-C-a-3-3

BLOCKED podlaskie-095-098 nmt:N-34-106-D-b-2-4,N-34-106-D-b-4-2,N-34-107-C-a-3-1

BLOCKED podlaskie-095-105 nmt:N-34-107-A-a-3-4

BLOCKED podlaskie-095-106 nmt:N-34-107-A-a-3-1,N-34-107-A-a-3-2,N-34-107-A-a-3-4

BLOCKED podlaskie-095-107 nmt:N-34-107-A-a-1-3,N-34-107-A-a-1-4,N-34-107-A-a-3-1,N-34-107-A-a-3-2

BLOCKED podlaskie-095-108 nmt:N-34-107-A-a-1-1,N-34-107-A-a-1-2,N-34-107-A-a-1-3,N-34-107-A-a-1-4

BLOCKED podlaskie-095-109 nmt:N-34-107-A-a-1-1,N-34-107-A-a-1-2,N-34-95-C-c-3-3,N-34-95-C-c-3-4

BLOCKED podlaskie-095-110 nmt:N-34-95-C-c-3-1,N-34-95-C-c-3-2,N-34-95-C-c-3-3,N-34-95-C-c-3-4

BLOCKED podlaskie-095-111 nmt:N-34-95-C-c-1-3,N-34-95-C-c-3-1,N-34-95-C-c-3-2

BLOCKED podlaskie-095-112 nmt:N-34-95-C-c-1-3,N-34-95-C-c-1-4,N-34-95-C-c-3-2

BLOCKED podlaskie-095-113 nmt:N-34-95-C-c-1-1,N-34-95-C-c-1-2,N-34-95-C-c-1-3,N-34-95-C-c-1-4

BLOCKED podlaskie-095-114 nmt:N-34-95-C-a-3-3,N-34-95-C-a-3-4,N-34-95-C-c-1-1,N-34-95-C-c-1-2

BLOCKED podlaskie-095-115 nmt:N-34-95-C-a-3-1,N-34-95-C-a-3-2,N-34-95-C-a-3-3,N-34-95-C-a-3-4

BLOCKED podlaskie-095-116 nmt:N-34-95-C-a-1-3,N-34-95-C-a-1-4,N-34-95-C-a-3-1,N-34-95-C-a-3-2

BLOCKED podlaskie-095-117 nmt:N-34-95-C-a-1-1,N-34-95-C-a-1-2,N-34-95-C-a-1-3,N-34-95-C-a-1-4

BLOCKED podlaskie-095-118 nmt:N-34-95-A-c-3-3,N-34-95-A-c-3-4,N-34-95-C-a-1-1,N-34-95-C-a-1-2

BLOCKED podlaskie-095-119 nmt:N-34-95-A-c-3-1,N-34-95-A-c-3-2,N-34-95-A-c-3-3,N-34-95-A-c-3-4

BLOCKED podlaskie-095-120 nmt:N-34-95-A-c-3-1,N-34-95-A-c-3-2

BLOCKED podlaskie-095-121 nmt:N-34-95-A-c-3-1,N-34-95-A-c-3-2

BLOCKED podlaskie-095-124 nmt:N-34-95-A-a-3-2,N-34-95-A-a-4-1

BLOCKED podlaskie-095-125 nmt:N-34-95-A-a-1-4,N-34-95-A-a-2-3,N-34-95-A-a-3-2,N-34-95-A-a-4-1,bdot:2001

BLOCKED podlaskie-095-126 nmt:N-34-95-A-a-1-2,N-34-95-A-a-1-4,N-34-95-A-a-2-1,N-34-95-A-a-2-3,bdot:2001

BLOCKED podlaskie-095-127 nmt:N-34-83-C-c-3-4,N-34-83-C-c-4-3,N-34-95-A-a-1-2,N-34-95-A-a-2-1,bdot:2001

BLOCKED podlaskie-095-128 nmt:N-34-83-C-c-3-2,N-34-83-C-c-3-4,N-34-83-C-c-4-3,bdot:2001

BLOCKED podlaskie-095-129 nmt:N-34-83-C-c-3-2,N-34-83-C-c-3-4,N-34-83-C-c-4-1,N-34-83-C-c-4-3,bdot:2001

BLOCKED podlaskie-095-130 nmt:N-34-83-C-c-1-4,N-34-83-C-c-2-3,N-34-83-C-c-3-2,N-34-83-C-c-4-1,bdot:2001

BLOCKED podlaskie-095-131 nmt:N-34-83-C-c-1-2,N-34-83-C-c-1-4,N-34-83-C-c-2-1,N-34-83-C-c-2-3,bdot:2001

BLOCKED podlaskie-095-132 nmt:N-34-83-C-a-3-4,N-34-83-C-a-4-3,N-34-83-C-c-1-2,N-34-83-C-c-2-1,bdot:2001

BLOCKED podlaskie-095-135 nmt:N-34-83-C-a-1-2,N-34-83-C-a-1-4,N-34-83-C-a-2-1,N-34-83-C-a-2-3,bdot:2001

BLOCKED podlaskie-095-136 nmt:N-34-83-A-c-3-4,N-34-83-A-c-4-3,N-34-83-C-a-1-2,N-34-83-C-a-2-1,bdot:2001

BLOCKED podlaskie-095-137 nmt:N-34-83-A-c-3-4,N-34-83-A-c-4-3,bdot:2001

BLOCKED podlaskie-095-139 nmt:N-34-83-A-c-1-4,N-34-83-A-c-2-3,N-34-83-A-c-3-2,N-34-83-A-c-4-1,bdot:2001

BLOCKED podlaskie-095-140 nmt:N-34-83-A-c-1-2,N-34-83-A-c-1-4,N-34-83-A-c-2-1,N-34-83-A-c-2-3,bdot:2001

BLOCKED podlaskie-095-141 nmt:N-34-83-A-a-4-3,N-34-83-A-a-4-4,N-34-83-A-c-2-1,N-34-83-A-c-2-2,bdot:2001

BLOCKED podlaskie-095-142 nmt:N-34-83-A-a-4-1,N-34-83-A-a-4-2,N-34-83-A-a-4-3,N-34-83-A-a-4-4,bdot:2001

BLOCKED podlaskie-095-143 nmt:N-34-83-A-a-2-3,N-34-83-A-a-2-4,N-34-83-A-a-4-1,N-34-83-A-a-4-2,bdot:2001,2009

BLOCKED podlaskie-095-144 nmt:N-34-83-A-a-2-1,N-34-83-A-a-2-2,N-34-83-A-a-2-3,N-34-83-A-a-2-4,bdot:2001,2009

BLOCKED podlaskie-095-145 nmt:N-34-71-C-c-4-3,N-34-83-A-a-2-1,N-34-83-A-a-2-2,bdot:2001,2009

BLOCKED podlaskie-095-146 nmt:N-34-71-C-c-4-3,N-34-71-C-c-4-4,N-34-83-A-a-2-1,N-34-83-A-a-2-2,bdot:2001,2012

BLOCKED podlaskie-095-147 nmt:N-34-71-C-c-4-1,N-34-71-C-c-4-2,N-34-71-C-c-4-3,N-34-71-C-c-4-4,bdot:2012,2001

BLOCKED podlaskie-095-148 nmt:N-34-71-C-c-2-3,N-34-71-C-c-2-4,N-34-71-C-c-4-1,N-34-71-C-c-4-2,bdot:2012,2009

BLOCKED podlaskie-095-149 nmt:N-34-71-C-c-2-1,N-34-71-C-c-2-2,N-34-71-C-c-2-3,N-34-71-C-c-2-4,bdot:2012,2009
