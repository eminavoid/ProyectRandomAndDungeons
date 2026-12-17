# Diseño de la mazmorra

Contrato del juego para ProyectRandomAndDungeons. Unity `6000.7.0f1`, pipeline URP. Lo que el juego debe ser está en las secciones de arriba. Lo que el greybox ya hace está en «Qué ya corre».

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

## Qué ya corre

Escena `Assets/_Project/Scenes/Greybox.unity`, semilla `12345`. Al entrar en Play, `DungeonGenerator` borra el bloqueo, colapsa el plano y hornea el NavMesh. Código en `Assets/_Project/Scripts`, namespace `Dungeon`.

Plano. Grilla 9×7, celda de 8 m. Módulos: sala chica 1×1 (claro 2,5 m), pasillo 1×1, salón 3×3 (claro 8 m). La entrada queda en la celda (1, 3) y el salón en el ancla (5, 2). Enchufes de código: muro, apertura, interior. Si la entrada no llega al salón, se reintenta con `semilla + n`, tope 24. El azar del plano es un `Unity.Mathematics.Random`.

Cámara y paso. Isométrica 3/4, órbita y zoom. El caminante gasta hasta 9 m por turno sobre el NavMesh y puede frenar en cualquier punto del camino. Espacio o el botón cierran el turno. Al hacer clic, una línea en el piso marca solo los metros que quedan de ese turno, no el camino entero. Al cerrar el turno, el ocupante marca los suyos, hasta 9 m, si se mueve. La línea se borra cuando el tramo termina y queda por debajo del anillo del arma. El pivote de la cápsula está en los pies (`baseOffset` 0); el mesh está un metro arriba.

Vista. El borde lo resuelve el shader, no una grilla de cuadrados. Desde el caminante salen rayos de 12 m y los muros los cortan; lo que está de este lado del rayo se ve en el color del bloqueo, con un fundido corto. Lo que esos rayos ya tocaron alguna vez queda en gris, con la forma del lugar. Lo que todavía no vieron no se dibuja: adelante hay negro y no se sabe qué hay. El ocupante sigue esa regla. En lo negro no aparece; en la memoria queda gris; a la vista recupera el color. El ataque pide tenerlo a la vista. Un clic en lo negro no mueve ni ataca.

Pelea. Un ocupante gris en el centro del salón, si su radio cabe en el claro. Dos `ScriptableObject`:

- `CreatureProfile`: nombre, PG, CA, bonificador de ataque, daño (`caras` + modificador) y sentido en metros. Caminante 11 PG, CA 14, ataque +5, 1d8+3, sentido 12 m. Ocupante 13 PG, CA 12, ataque +4, 1d6+2, sentido 9 m.
- `Weapon`: nombre y alcance en metros. La Hoja del caminante llega a 1,5 m. El Asta del ocupante llega a 3 m. Un anillo en el piso marca ese radio. El clic y el botón Atacar usan el alcance del arma de quien pega.

El ataque es `d20 + bonificador` contra la CA. Un 1 falla. Un 20 pega y tira el dado de daño dos veces; el modificador no se duplica. Los dados salen de otro `Unity.Mathematics.Random` armado con la semilla y el índice de tirada. El jugador actúa primero, camina y ataca una vez por turno, en cualquier orden. Al cerrar el turno, si un rayo de 9 m llega al caminante, el ocupante camina hasta 9 m, frena en el borde de su arma y pega si ya está a alcance. El destino se recorta al piso del salón. Si el rayo no llega, gasta el turno volviendo al centro y no ataca. PG del ocupante a 0: victoria. PG del caminante a 0: derrota. Reintentar recarga la escena.

## Qué no está

No hay clases, inventario, habilidades ni forma de swing. El arma no describe el arco ni la estocada: eso queda para la habilidad que la use. No hay puertas (el enchufe «puerta» del contrato no está en el código), ni etiquetas de sala, ni presupuesto de encuentro o de tesoro, ni loot, ni más de un ocupante. No hay ataques de oportunidad, dash, salto ni terreno difícil. No hay luz brillante, tenue ni oscuridad del SRD: el sentido es un radio del perfil. El ocupante no sale del salón. El arte sigue siendo bloqueo gris.
