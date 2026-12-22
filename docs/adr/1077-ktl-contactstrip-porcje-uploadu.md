# ADR 1077 — Porcje uploadu i attach `ContactStrip`

**Status:** Proposed (agent `grok-woda-szew-s25`, 2026-12-22). Czas `Publication.Ms` w playerze: `UNVERIFIED` (karta bez Unity).
**Data:** 2026-12-22

## Kontekst

`KtlFrame.LimitMs=4` (`WORKING_VALUE`). `ContactStrip.PrepareMeshStages` kopiował wierzchołki i indeksy porcjami, ale kończył jednym `Mesh.ApplyAndDisposeWritableMeshData`. `Attach` ustawiał `MeshCollider.sharedMesh` w tym samym kroku co `AddComponent`. Niepodzielny upload całej siatki styku (np. `092-091`: 161510 wierzchołków, 367362 indeksów) mógł przekroczyć budżet jednego `MoveNext`.

## Decyzja

1. Upload idzie przez `SetVertexBufferParams` / `SetVertexBufferData` oraz `SetIndexBufferParams` / `SetIndexBufferData` w porcjach `VertexChunk=8192` i `IndexChunk=16384` (`WORKING_VALUE`). Każda porcja kończy się `yield`.
2. Przy streamingu `KtlSurfaces` woła `AttachStages`: `AddComponent<MeshCollider>` i `sharedMesh` są osobnymi krokami. `Cook` (`Physics.BakeMesh`) zostaje przed attach, żeby `sharedMesh` nie gotował siatki ponownie.
3. `Attach` zostaje synchroniczny dla testów Wave24 i ścieżki bez streamingu; wewnętrznie drenuje `AttachStages`.

## Konsekwencje

C# kopia największej porcji na kaflach odbioru mieści się w 4 ms (pomiar offline). Czas Unity `SetVertexBufferData`, `SetVertexBufferParams` i `sharedMesh` w playerze zostaje `UNVERIFIED`.
