# Przed zmianą (WORKING_VALUE)
W bazie CargoFit rozstrzyga zgodność, brak BulkLotChoice. Model porównawczy liczony ręcznie bierze kolejno najcięższe mieszczące się partie, przy remisie po ID Ordinal. Limity 10 kg i 10 l, deklaracja LooseBulk. Dane jako ID(kg,l).
- C(5,6), A(6,5), B(5,4) → A (6,5). Budżety nowego modelu 100 i 2.
- a(10,9), Z(4,4), b(6,6) → a (10,9). Budżet 100.
- Pierwszy zestaw przy null → Unknown, przy None → Incompatible. Bez wyboru.
