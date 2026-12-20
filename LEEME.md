# Chatarra Celeste — prototipo, Mundo 1

Rama independiente `chatarra-celeste`. Unity 6000.0.58f2, pipeline integrado, sin modelos externos.

- `Assets/Resources/Modelos/*.txt`: naves, cabina y enemigos en texto (`caja|cil|cono|esf|tubo`, color, `!` = brilla, `grupo` = pieza móvil). Vista previa: `python3 herramientas/ver_modelo.py cabina salida.png cabina`.
- `Juego.Guion()`: la misión, segundo por segundo. `Armas.D`: armas. `Interfaz.Mira()`: la forma de cada mira; el color sale del arma y no cambia por ningún otro motivo.
- `Forja3DPreparar` vuela la misión con tres pilotos automáticos antes de compilar; deja fotos y `prueba.txt` junto al APK.
