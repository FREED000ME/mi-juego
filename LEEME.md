# Chatarra Celeste — prototipo, mundos 1 y 2

Rama independiente `chatarra-celeste`. Unity 6000.0.58f2, pipeline integrado, sin modelos externos.

- `Assets/Resources/Modelos/*.txt`: naves, cabina y enemigos en texto (`caja|cil|cono|esf|tubo`, color, `!` = brilla, `grupo` = pieza móvil). Vista previa: `python3 herramientas/ver_modelo.py cabina salida.png cabina`.
- `Juego.Guion()`: la misión, segundo por segundo. `Armas.D`: armas. `Interfaz.Mira()`: la forma de cada mira; el color sale del arma y no cambia por ningún otro motivo.
- `Forja3DPreparar` vuela la misión con tres pilotos automáticos antes de compilar; deja fotos y `prueba.txt` junto al APK.
- `Garaje.cs`: mejoras (XP), trajes y temas (tuercas), paletas de color y precios. Las piezas viven en `mejoras_fuera`, `mejoras_cabina`, `piloto_N`, `manos_N`, `tema_N_*`.
- `arma_N.txt`: modelo de cada arma; `Cabina.Arma()` las cambia con animación.
- `Ambiente.cs` + `Cielo.shader`: cielo de cada nivel (nubes, luna, estrellas, Vía Láctea, galaxia espiral) y mezcla entre momentos.
- `EscenarioMar.cs`, `Mar.shader`, `Acorazado.cs`: Mundo 2. `Juego.GuionMar()` es su guion.
