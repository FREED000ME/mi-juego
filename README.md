# Pedal Express

Juego de mundo abierto para Android: eres repartidor en bici en una ciudad grande. Entregas pedidos, esquivas tráfico, peatones, perros y el tren, y usas toda la ciudad como un skatepark: rampas de obra, techos de la escuela, estacionamiento del hospital, barandales, bancas y jardineras.

Proyecto Unity 6000.0.58f2 (pipeline integrado) que compila con Forja3D (plantilla `basica`). `Assets/Editor/Forja3DPreparar.cs` monta todo antes de compilar: Player (horizontal, GLES3), ícono, materiales, mapa OSM opcional y la escena. Todo lo demás (ciudad, modelos, sonidos) se genera por código al arrancar.

## Controles

| Táctil | Teclado | Efecto |
| --- | --- | --- |
| Palanca izquierda | WASD / flechas | Girar. Abajo = frenar. Pedaleas solo (autopedaleo, se apaga en Ajustes). |
| SALTO (mantener y soltar) | Espacio | Brinco con carga. |
| GIRO (en el aire) | J | Giro de 360°/720°… (con la palanca a la izquierda gira al otro lado). |
| MORTAL (en el aire) | K | Mortal atrás. |
| POSE (en el aire) | L | Superman. Suéltalo antes de caer. |
| MANUAL (en el suelo, mismo botón que GIRO) | Shift | Caballito: mantiene vivo el combo. |
| RING | B | Timbre: los peatones se apartan. |
| II | Esc | Pausa (misiones, medallas, logros, mapa, ajustes). |
| Minimapa | M | Mapa grande. |
| Pedidos | P | Teléfono con pedidos libres. |

Aterriza con los giros y mortales completos (múltiplos de 360°, con tolerancia según la bici) o te caes. Cae sobre barandales, bancas, bordes y coping de los cuartos de tubo para hacer grind.

## Sistemas

- **Ciudad** (`GeneradorCiudad.cs`): 9×9 manzanas (~850 m): centro con torres, oficinas, casas con patio, parque, skatepark, escuela, hospital, bomberos, policía, tiendas, plaza de comida, obras, zona industrial y una vía de tren con cruces.
- **Mapa real** (`CargadorOSM.cs`): si pones un mapa de OpenStreetMap en `Assets/PedalExpress/Mapa/` (ver abajo), el juego usa sus calles, edificios (con altura) y lugares reales.
- **Construcción** (`ConstructorCiudad.cs`): calles, banquetas, pasos peatonales, edificios con ventanas que se encienden de noche, faroles, árboles, bancas, hidrantes, paradas, kickers, jardineras, y los sitios especiales con rampas, cuartos de tubo, brechas y barandales. Todo se junta en mallas por sector de 120 m.
- **Bici** (`Jugador.cs`): física arcade, rampas y cuartos de tubo (aire vertical con medio giro automático), trucos, grind, manual, combos con multiplicador, caídas.
- **Tráfico** (`Trafico.cs`): autos de diseño 2027 (sedán, SUV, compacto, pickup, deportivo, taxi), patrulla, ambulancia, camión de bomberos (con sirenas) y autobús escolar. Algunos conductores se enojan y te persiguen; si atropellas peatones o golpeas una patrulla te busca la policía.
- **Peatones y perros** (`Peatones.cs`): esquivan la bici, se caen si los golpeas; los perros de los patios te persiguen.
- **Tren** (`Tren.cs`): cruza la ciudad, baja las plumas y suena la campana. Si estás en la vía, ¡sal!
- **Día y noche** (`Tiempo.cs`): 1 hora de juego = 1 minuto. Cielo, sol, luna, estrellas, faroles, ventanas, faro de la bici.
- **Misiones** (`Actividades.cs`): 12 misiones de historia, pedidos libres en el teléfono, desafíos con medallas Bronce/Plata/Oro/Diamante (puntos en zona, contrarreloj, brechas, huida de perro, huida de auto, carrera contra el tren).
- **Tiendas y casa** (`Catalogo.cs`, `Interfaz.cs`): 8 bicis, cascos, playeras, pantalones, tenis, mochilas térmicas, botellas de agua más grandes, faros, caja térmica, amortiguador, llantas, consumibles. En casa: armario, garaje (color de la bici) y dormir.
- **Agua**: se gasta al pedalear; sin agua vas al 55 %. Rellena en las estaciones azules.
- **Guardado** (`Progreso.cs`): PlayerPrefs.

## Usar una ciudad real (OpenStreetMap)

1. Entra a https://www.openstreetmap.org, ubica la zona (ideal: 1–1.5 km de lado) y pulsa **Exportar** → **Exportar** (descarga `map.osm`).
2. Renómbralo con el nombre de la ciudad y extensión `.xml`, por ejemplo `guadalajara-centro.osm.xml` (Unity solo lee texto con extensiones conocidas).
3. Súbelo a `Assets/PedalExpress/Mapa/` y vuelve a compilar.

Se toman calles (`highway`), edificios (`building`, `height`, `building:levels`), vías (`railway=rail`) y lugares (`amenity`, `shop`, `leisure`). Lo que falte se coloca junto a calles reales. El juego muestra el crédito «Mapa © colaboradores de OpenStreetMap (ODbL)», que exige la licencia. No se usan Google Maps ni sus modelos 3D: sus términos prohíben extraerlos y usarlos sin conexión.

## Modelos de Meshy (siguiente fase)

Hoy todo está modelado por código. Los modelos generados con Meshy (ciclista, bicis, atuendos, vehículos, perro, peatones) pueden reemplazar a los de `Modelos.cs` cuando se aprueben.
