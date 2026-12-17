# WFC del plano gris

Reemplazar el bloqueo armado a mano por un WFC de módulos que, con una semilla, siga produciendo una sala chica y un espacio abierto, y deje intactos el turno de 9 m y la cámara.

Este corte ya está en `develop`. La escena `Assets/_Project/Scenes/Greybox.unity` guarda el plano de la semilla 12345. Al entrar en Play, `DungeonGenerator` vuelve a generarlo. La pelea del salón se sumó después: el estado actual está en `Docs/design.md`, sección «Qué ya corre».

## Qué se construye

Un generador en `Assets/_Project/Scripts/Generation` que corre al entrar en Play sobre el `NavMeshSurface` que ya está en `Geometry`. Borra el bloqueo anterior, colapsa el plano y vuelve a crear pisos y muros con primitivas. `Assets/_Project/Scripts/Turns/TurnMovement.cs` y la cámara no cambian. El caminante reaparece en la entrada y el NavMesh se hornea de nuevo con `BuildNavMesh()`.

La celda mide 8 m. El catálogo inicial es chico y cada módulo puede rotar:

- Sala chica, 1x1, una sola apertura.
- Pasillo, 1x1, abierto en dos lados opuestos.
- Salón, 3x3, una sola apertura. Ocupa nueve celdas de una vez y declara un claro libre mayor.

La entrada (sala chica) y el salón se colapsan antes que el resto. Los enchufes que se tocan tienen que coincidir: muro con muro, apertura con apertura. Si la entrada no llega al salón, se reintenta con `semilla + n` y un tope. El azar es un `Unity.Mathematics.Random` creado con esa semilla. No hay jefe con reglas, ni tesoro, ni encuentros: el salón solo cumple el papel de espacio abierto.

```mermaid
flowchart LR
  seed[Semilla] --> collapse[Colapso de modulos]
  collapse --> repair[Camino entrada a salon]
  repair --> boxes[Primitivas]
  boxes --> nav[NavMesh]
  nav --> walk[Turno de 9 m]
```

## Comprobación

La misma semilla, corrida dos veces, deja los mismos anclas y rotaciones. Una semilla de prueba incluye al menos una sala chica y un salón, y el camino entre ambos mide más de 9 m. La consola queda sin errores.

El contrato general del juego sigue en `Docs/design.md`.
