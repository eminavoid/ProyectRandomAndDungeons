# SRD 5.2.1 — consulta del proyecto

Reglas de juego para ProyectRandomAndDungeons, partidas del System Reference Document 5.2.1. Cada conjuro, condición, objeto, dote, clase y criatura tiene su propio archivo. El texto de las reglas queda en inglés, como en el SRD.

This work includes material from the System Reference Document 5.2.1 (“SRD 5.2.1”) by Wizards of the Coast LLC, available at https://www.dndbeyond.com/srd. The SRD 5.2.1 is licensed under the Creative Commons Attribution 4.0 International License, available at https://creativecommons.org/licenses/by/4.0/legalcode.

No hace falta otra atribución a Wizards. El aviso legal está en `license.md`.

## Cómo buscar

1. Busca el término en `index.jsonl`. Cada línea es un título, con archivo, ancla, página y tipo.
2. Abre ese archivo. Si `anchor` no está vacío, el título es un subtítulo dentro del archivo.
3. La regla vigente es ese archivo. No la completes con el Player's Handbook, el Monster Manual ni aventuras.

```
rg -i "grappled" Docs/srd/index.jsonl
```

`INDEX.md` lista los archivos por capítulo. Para un nombre concreto, `index.jsonl` es más corto de leer.

## Qué hay

| Carpeta | Qué es |
| --- | --- |
| `playing-the-game/` | Tiradas, acciones, combate, daño |
| `character-creation/` | Creación, niveles, multiclase |
| `classes/` | Clases, rasgos y listas de conjuros |
| `character-origins/backgrounds/` | Trasfondos |
| `character-origins/species/` | Especies |
| `feats/` | Dotes, por grupo (`origin`, `general`, `fighting-style`, `epic-boon`) |
| `equipment/` | Equipo, armas, armadura |
| `spells/` | Un archivo por conjuro |
| `rules-glossary/` | Una entrada por término, condiciones incluidas |
| `gameplay-toolbox/` | Viaje, veneno, trampas, encuentros |
| `magic-items/` | Un archivo por objeto mágico |
| `monsters/` | Cómo se lee un stat block |
| `monsters-a-z/` | Una criatura por archivo |
| `animals/` | Animales |

Conteo de fichas: 339 conjuros, 155 entradas de glosario, 258 objetos mágicos, 235 monstruos, 95 animales, 17 dotes, 12 clases.

## Pies y metros

El SRD habla en pies. Este proyecto convierte 5 pies = 1,5 m. Esa conversión está en `Docs/design.md`, no en estos archivos.

## Cambios respecto del SRD 5.1

`converting-5.2.1.md` es un índice de títulos de la guía *Converting to System Reference Document 5.2.1*: nombre nuevo, regla nueva, regla revisada o bloque omitido. Esa guía solo permite imprimirla o fotocopiarla para uso personal, así que su prosa no está copiada. Para implementar, usa el archivo del SRD 5.2.1.

## Límites de esta copia

Las tablas salen como filas (`Fuerza | qué mide`), no como grilla. Un recuadro del PDF a veces queda en medio del párrafo que lo rodea. En Dados de la prueba (D20 Tests) el PDF numera los pasos desde el 4; no se inventaron los anteriores.
