# Cromacorre

Runner de puzles en 3D para Android. El corredor es de cristal, avanza solo y **solo pisa superficies de su mismo color**. Se tiñe con tintas, sube paredes, rueda a los costados de los bloques y pasa por debajo de ellos.

Proyecto Unity 6000.0.58f2 (pipeline integrado) que compila con Forja3D (plantilla `basica`). `Assets/Editor/Forja3DPreparar.cs` monta todo antes de compilar: Input System, Player, ícono, materiales, niveles y escena.

## Controles

| Gesto | Teclado | Efecto |
| --- | --- | --- |
| Deslizar a la derecha / izquierda | → / ← (D / A) | Girar si hay suelo de tu color. Si no, rodar a la pared lateral del bloque (o pegarse a la pared de al lado si es de tu color). |
| Deslizar hacia abajo | ↓ (S) | Pasar debajo del bloque (giro de 180°). |
| Tocar | Espacio | Empezar / seguir |
| Tocar «Reiniciar» (arriba a la derecha) | R | Reiniciar el nivel |

Sin tocar nada: si chocas con una pared de tu color, la subes; al llegar al borde, rodeas la arista. Si la superficie de enfrente no es de tu color, pierdes.

## Colores

Rojo 1, amarillo 2, azul 4. Mezclar = sumar: naranja 3, morado 5, verde 6, marrón 7 (no pisa nada). Cristal = 0 (transparente).
Los bloques llevan un patrón para daltonismo: rayas diagonales (rojo), puntos (amarillo), líneas horizontales (azul); las mezclas suman patrones.

## Formato de nivel (`Assets/Cromacorre/Niveles/*.json`)

```json
{ "titulo": "1 · Cristal", "pista": "…", "velocidad": 2.4, "direccion": "N",
  "capas": [ { "filas": ["..R..", "..=.."] }, { "filas": ["..M..", "..P.."] } ] }
```

Cada capa es una altura (capa 0 abajo). En cada capa la primera fila es el norte; las columnas van de oeste a este. `direccion`: N, S, E u O. Los niveles se juegan en orden alfabético de archivo.

| Símbolo | Bloque | Símbolo | Celda (espacio vacío) |
| --- | --- | --- | --- |
| `#` | neutro (nunca se pisa) | `P` | inicio (exactamente 1) |
| `=` | cristal | `M` | meta |
| `R` `Y` `A` | rojo, amarillo, azul | `r` `y` `a` | tinta roja, amarilla, azul (se mezcla) |
| `N` `V` `L` | naranja, verde, morado | `~` | limpiador (vuelve a cristal) |
| `1`–`7` | puerta del color con ese número | `k` | llave |
| `X` | cerrojo (abre con todas las llaves) | `c` | punto de control |
| `.` | vacío | `^` | picos |
|  |  | `e` | mancha (enemigo que patrulla) |
|  |  | `*` | estrella (3 por nivel) |
|  |  | `S` | rincón secreto (medalla Explorador) |
|  |  | `o`/`O`, `q`/`Q` | parejas de portales |
|  |  | `!` | invierte el color (complementario) |
|  |  | `?` | invierte los controles |

Bloques dinámicos (cambian con cada paso): se declaran en `"dinamicos"` con su `simbolo` y `tipo`:
`intermitente` (`periodo`, `encendido`, `desfase`), `ciclo` (`colores`, `periodo`) o `movil` (`eje`, `amplitud`, `periodo`).
`forma`: `cubo`, `redondo`, `hexagono`, `cilindro` o `gema` (solo cambia el aspecto). `cielo`: paleta 0–14.

Los niveles se generan con `python3 tools/niveles.py` (constructor por tortuga en `tools/constructor.py`).

## Modos, vistas y progreso

- Menú: minimapa 3D con las 15 torres; las bloqueadas en gris. Panel previo con intentos, estrellas e ítems (2 por partida).
- Ítems: esfera arcoíris (8 s pisando cualquier color), escudo, reloj lento, imán.
- Vidas: 5; cada caída cuesta una; se recupera una cada 10 minutos.
- Modo infinito: camino generado sin fin (`Generador.cs`), récord de distancia, premio cada 200 m.
- Vistas: 3ª persona, 1ª persona, realidad virtual (visor de cartón, giroscopio) y realidad aumentada (cámara del teléfono).
- 17 medallas, varias son huevos de pascua.

## Comprobar que un nivel tiene solución

```
python3 tools/simulador.py Assets/Cromacorre/Niveles/*.json
```

Comprueba también que las 3 estrellas de cada nivel se puedan recoger. El simulador usa las mismas reglas que `Assets/Scripts/Motor.cs`: si cambias una, cambia la otra.

## Logotipo

`python3 tools/logo.py` regenera `Assets/Cromacorre/Arte/` (ícono clásico, capas del ícono adaptativo de Android y logo de la portada).
