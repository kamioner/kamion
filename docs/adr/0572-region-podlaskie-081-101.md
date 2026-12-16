# ADR 0572 — Rudniki, podlaskie-081-101

16.12.2026 • karta 186 • GIS zweryfikowany, odbiór Win64 oczekuje.

## Decyzja

Zgodnie z ADR 0166 i 0203 zachowujemy pole (−19, 1) i trasę DK64 W → E. Graf OSM 155077693 spina oba szwy, w obu kierunkach przechodzi przez 4 węzły. Pozostawiamy maxaxleload=10 t z danych podlaskie-261108. Źródło tagu wskazuje 2017 r. Aktualna dopuszczalność konkretnego zestawu UNVERIFIED. Brak relacji zakazu skrętu i tagu budowy na tej drodze.

EPSG:2180 [738059,597247,740107,599295], kotwica [739083,598271,106.15] PL-EVRF2007-NH. Indeks offline NMT 2025 i orto 2024, BDOT10k 2002. Zachowujemy obrysy źródłowe. Na północnym odcinku drogi lokalnej orto i BDOT potwierdzają fronty domów z zabudową gospodarczą w głębi. Nie rozciągamy tego układu na DK64.

## Konsekwencje

Szwy W i E zgodne w GIS. Sprawdzić ciągłość nawierzchni w streamingu 0,416 m za W oraz południowy dojazd polny przy n2110616187 widoczny na orto poza grafem. N wymaga 081-102. Na S brak przecięcia grafu. Kadry i logi w artifacts/tile-podlaskie-081-101-s25/WYNIKI.md.
