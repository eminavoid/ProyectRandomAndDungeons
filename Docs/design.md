# Diseño de la mazmorra

Contrato del juego para ProyectRandomAndDungeons. Unity `6000.7.0f1`, pipeline URP. Este documento no implementa el generador.

## Pilares

- Dungeon crawler 3D por turnos, con mecánicas de D&D 5.5 tomadas del SRD 5.2.1 (CC-BY-4.0). La consulta está en `Docs/srd/`. No se copia texto del Player's Handbook, del Monster Manual ni de aventuras.
- La mazmorra sale de una semilla. La misma semilla produce el mismo plano y el mismo contenido.
- La cámara es isométrica 3/4, con rotación y zoom al estilo Baldur's Gate 3.
- El espacio de juego es continuo. No hay grilla de movimiento. La grilla existe solo dentro del generador.
- Clases, dados, CD, acciones, encuentros y tesoro viven en `ScriptableObject`.
- Namespace raíz `Dungeon`. Código y arte de juego en `Assets/_Project/`.

## Estética

El look no está cerrado. De Exanima se toma el peso del lugar: piedra, luz práctica y materia que se siente sólida. No se toma el techo bajo ni la claustrofobia como regla. De Risk of Rain 2 se toma la lectura: formas claras, pocos materiales y color de acento solo para loot, enemigos e interactivos.

Los temas de lugar son variantes, no un único estilo. Los primeros ejemplos son un templo abandonado y una necrópolis subterránea. Otros temas se definen después. El render es URP. El primer arte es bloqueo gris.

## Escala

El plano mezcla salas chicas, pasillos y espacios abiertos. Una sala chica sirve para un encuentro breve. Un espacio abierto tiene que poder alojar, más adelante, una criatura grande o un grupo.

Cada módulo declara su huella y un claro libre, en metros de radio. El claro libre es el círculo donde puede pararse una criatura o desplegarse un grupo. La grilla del WFC usa celdas chicas e iguales. Una sala grande es un solo módulo que ocupa varias celdas, por ejemplo 2x2 o 3x3.

## Cámara y turnos

La cámara mira en isométrica 3/4. Rota y hace zoom. No se fija a casillas.

Un turno de movimiento gasta metros a lo largo de un NavMesh. La conversión es fija: 5 pies = 1,5 m. Una velocidad de 30 pies son 9 m. El clic traza el camino y el recorrido se corta cuando se agotan los metros. El personaje puede detenerse en cualquier punto del camino, no solo en el centro de una celda.

La primera versión no incluye ataques de oportunidad, dash, salto ni terreno difícil. Esas reglas se agregan después, sobre el mismo presupuesto de metros.

## Generación macro

El macro es un Wave Function Collapse de módulos hechos a mano. No se extrae un tileset de una imagen. El algoritmo es el del artículo de Vectorized: cada celda empieza con todas las posibilidades, se colapsa la de menor entropía, se propagan las restricciones a los vecinos y, si una celda se queda sin opciones, se vuelve atrás.

Un módulo tiene:

- huella en celdas (`1x1`, `2x2`, `3x3`);
- claro libre, en metros;
- enchufes norte, este, sur y oeste: muro, apertura o puerta;
- etiqueta de uso: entrada, combate, tesoro, descanso o jefe;
- escala: chica, normal o abierta.

La entrada y el jefe se colapsan antes que el resto del plano. Dos enchufes que se tocan tienen que coincidir. Un módulo de varias celdas reserva todo su rectángulo de una vez.

## Generación micro

El micro no es WFC. Corre cuando el plano ya está fijo. Las salas se recorren en orden estable (primero la coordenada de la celda ancla, después el id del módulo). Cada sala gasta un presupuesto de encuentro y un presupuesto de tesoro, leídos de `ScriptableObject`.

Un encuentro es un grupo de criaturas. Más adelante puede ser una sola criatura grande. Solo se acepta si el radio de la criatura, o el despliegue del grupo, cabe en el claro libre del módulo. Los marcadores de aparición y de tesoro caen dentro de ese claro.

Un WFC chico para muebles y cobertura queda para después, apoyado en anclas del propio módulo.

## Qué no hace el WFC

El colapso local no garantiza un camino de la entrada al jefe, un ritmo de salas ni un reparto de botín. Esas tres cosas se resuelven fuera del colapso:

- la entrada y el jefe se fijan antes;
- después del colapso, un relleno comprueba que la entrada alcanza al jefe por aperturas y puertas;
- el botín y los monstruos salen del presupuesto del micro, no de la entropía de los enchufes.

Si el relleno no conecta entrada y jefe, el intento se descarta.

## Determinismo

La semilla alimenta un `Unity.Mathematics.Random` creado para esa generación. No se usa `UnityEngine.Random` ni un `System.Random` compartido.

El orden del consumo es fijo: plano, reintentos, y después las salas en orden estable. Un reintento no rebobina a la misma secuencia. Usa `semilla + n`, con `n` igual al número de intento y un tope de intentos. La misma semilla recorre los mismos intentos y, si alguno conecta, deja el mismo plano y el mismo contenido.

## Primer hito jugable

Después de este documento, el primer código es un bloqueo gris:

- instanciar el plano con primitivas;
- en el mismo resultado, al menos una sala chica y un espacio abierto;
- NavMesh en runtime con `com.unity.ai.navigation`;
- una cápsula que camina hasta 9 m por turno;
- un control de fin de turno.

Sin monstruos, sin loot y sin malla definitiva. El código va en `Assets/_Project/Scripts`, namespace `Dungeon`.
