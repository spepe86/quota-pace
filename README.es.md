# Abo Verbrauch Timer

[Deutsch](README.md) · [English](README.en.md) · [Русский](README.ru.md) · **Español**

Un pequeño widget para el escritorio de Windows. Muestra **qué porcentaje de una
cuota recurrente puedes haber consumido en este momento** — para que te des
cuenta de que vas demasiado rápido antes de que el límite te frene.

![El widget](docs/widget-es.png)

Está pensado para suscripciones de IA con límite semanal, diario o mensual, pero
funciona con cualquier cuota que vuelva a empezar con regularidad: datos móviles,
cuota de impresión, objetivo de ahorro, lo que sea.

Gratuito, de código abierto, sin cuenta, sin publicidad, sin acceso a la red.
**85 KB, sin requisitos previos de instalación, sin entorno de ejecución.**

---

## Contenido

- [Qué calcula](#qué-calcula)
- [Lo más importante primero: tu momento de reinicio](#lo-más-importante-primero-tu-momento-de-reinicio)
- [Tipos de ciclo](#tipos-de-ciclo)
- [Preajustes](#preajustes)
- [Manejo](#manejo)
- [Configuración](#configuración)
- [Consumo de recursos](#consumo-de-recursos)
- [Varias pantallas](#varias-pantallas)
- [Instalación](#instalación)
- [Compilarlo tú mismo](#compilarlo-tú-mismo)
- [Archivo de configuración](#archivo-de-configuración)
- [Licencia](#licencia)

---

## Qué calcula

El cálculo es deliberadamente simple y comprensible:

```
Parte del ciclo       = tiempo transcurrido desde el reinicio / duración del ciclo completo
Consumo permitido (%) = (100 % − reserva) × parte del ciclo
```

Transcurrido un cuarto de la semana puede haberse ido un cuarto del presupuesto;
transcurrida la mitad, la mitad. No hay nada más detrás — y ese es justamente el
sentido: una línea recta en la que puedes ver si consumes demasiado rápido.

La **reserva** es lo que debe quedar al final del ciclo. Con un 10 % de reserva,
la línea de referencia no sube hacia el 100 %, sino hacia el 90 %. En la barra,
esa zona está marcada aparte con un rayado a la derecha. Abajo a la derecha se
indica cuánto porcentaje supone eso al día o por hora.

### Lo que expresamente *no* hace

El widget **no consulta a ningún proveedor**. No tiene credenciales, no tiene
acceso a la red y no conoce tu consumo real. Solo extrapola el tiempo.

Es una decisión consciente: no existe ninguna interfaz oficial con la que se
pudiera leer el consumo de forma fiable, y no queríamos construir una herramienta
que para ello te pidiera tus credenciales. Tu valor real lo sigues consultando
donde está — en Claude, por ejemplo, con `/usage`; en ChatGPT, en el área de la
cuenta. El widget te dice dónde **podrías estar**; la comparación la haces tú.

El cálculo del tiempo funciona internamente en UTC. Con el cambio al horario de
verano o de invierno, una semana dura en realidad 167 o 169 horas, mientras que
la hora de reinicio en el reloj de pared no cambia — así la línea de referencia
sigue siendo correcta. Si el propio momento de reinicio cae en la hora que se
salta o en la que se repite, se resuelve de forma inequívoca en lugar de
dispararse dos veces o ninguna.

---

## Lo más importante primero: tu momento de reinicio

**En casi todas las suscripciones de IA, el reinicio depende de cada cuenta.** El
día de la semana, el día del mes y la hora son distintos para cada usuario y
tampoco se pueden calcular a partir del inicio de la suscripción.

Si a ti te aparece «Reinicio jue., 12:00», eso **no** significa que a todos los
demás les toque también el jueves a las doce. Por eso esta herramienta no rellena
por ti ninguna hora que solo sería una suposición.

**Así que compruébalo una vez e introdúcelo:**

| Proveedor | Dónde consultas tu propio reinicio |
|---|---|
| Claude (web) | claude.ai → Settings → Usage |
| Claude Code | comando `/usage` |
| ChatGPT | aviso al alcanzar el límite |
| Codex | chatgpt.com/codex/settings/usage o `/status` |
| Gemini | gemini.google.com → Configuración → Límites de uso |
| Cursor | Dashboard → Spending |
| Perplexity | Cuenta → Credits |

Una vez introducido, seguirá siendo correcto — hasta que el proveedor cambie algo.

---

## Tipos de ciclo

| Tipo | Para qué | Ajuste |
|---|---|---|
| **Diario** | cuotas diarias | hora |
| **Semanal** | límites semanales | día de la semana + hora |
| **Mensual** | cuotas mensuales, ciclos de facturación | día del mes + hora |
| **Intervalo** | ventanas deslizantes que empiezan con tu uso | duración en horas |

Los tres primeros se rigen por el reloj de pared. El **intervalo** es la
respuesta a las ventanas deslizantes como la sesión de 5 horas de Claude o la
ventana horaria de ChatGPT: esas no van a horas fijas, sino que arrancan con tu
primer uso. Para eso está el comando **«Iniciar intervalo ahora»** — un clic
cuando empiezas a trabajar y la indicación va sincronizada con tu ventana.

El día del mes se ajusta a la longitud del mes: quien elija el 31 obtendrá en
febrero el 28 o el 29.

---

## Preajustes

En la ventana de configuración hay preajustes listos para las suscripciones más
extendidas. Establecen la **forma del ciclo** y, donde está documentada, la hora.

> **Datos a 1 de agosto de 2026.** Los proveedores cambian sus límites en
> cualquier momento y casi siempre sin avisar. Los preajustes son un punto de
> partida, no una promesa. Comprueba una vez tu propio momento de reinicio.

| Preajuste | Ciclo | Momento de reinicio |
|---|---|---|
| Claude Pro / Max — sesión | intervalo 5 h | deslizante, tú marcas el inicio |
| Claude Pro / Max — semana | semanal | **ligado a la cuenta**, `/usage` |
| Claude Free — sesión | intervalo 5 h | deslizante, tú marcas el inicio |
| ChatGPT Plus / Go | intervalo 3 h | deslizante, tú marcas el inicio |
| ChatGPT Free | intervalo 5 h | deslizante, tú marcas el inicio |
| Codex — ventana | intervalo 5 h | deslizante, `/status` |
| Codex — semana | intervalo 7 d | **ligado a la cuenta**, `/status` |
| ChatGPT Deep Research | intervalo 30 d | desde tu primer uso |
| Gemini App | intervalo 5 h | deslizante |
| Google Antigravity | intervalo 5 h | deslizante |
| **GitHub Copilot** | **mensual** | **igual para todos: día 1 del mes, 00:00 UTC** |
| **Gemini API** | **diario** | **igual para todos: 00:00 hora del Pacífico** |
| Cursor | mensual | **ligado a la cuenta**, tu día de facturación |
| Perplexity | mensual | **ligado a la cuenta**, tu día de facturación |

Solo las dos entradas en negrita valen realmente igual para todos. En todas las
demás tienes que consultar tu propio momento — por eso la ventana te muestra,
debajo de la selección, dónde encontrarlo.

A propósito **no** se han incluido los límites cuyo momento de reinicio no se
pudo documentar, por ejemplo los límites de peticiones de la API de Anthropic:
esos funcionan con un cubo de tokens que se rellena de forma continua y no
tienen ningún inicio de ciclo que se pudiera mostrar.

---

## Manejo

| Acción | Efecto |
|---|---|
| arrastrar | mover la ventana; la posición se recuerda |
| `−` / `+` abajo | reserva en pasos de 1 % |
| rueda del ratón sobre el widget | también la reserva |
| **clic en el logotipo** | abre [lets-do.media](https://lets-do.media) en el navegador |
| `×` arriba a la derecha | salir |
| **clic derecho** | menú contextual |
| **icono del área de notificación** | el clic izquierdo trae el widget de vuelta, el clic derecho abre el menú |

El widget, a propósito, **no** aparece en la barra de tareas ni en el conmutador
Alt+Tab — al fin y al cabo debe funcionar en segundo plano. Para que aun así no
pueda perderse nunca, está el icono del área de notificación: un clic izquierdo
lo trae de vuelta, incluso si ha acabado en una pantalla que ya se ha
desconectado.

Si alguna vez no hay manera, queda la salida de emergencia:

```bash
AboVerbrauchTimer.exe --reset-position
```

---

## Configuración

Clic derecho → **Configuración...**

![Ventana de configuración](docs/einstellungen-es.png)

Las horas, los minutos, los días de la semana y los días del mes son cuadrículas
para hacer clic en lugar de listas desplegables — cada valor está exactamente a
un clic. Los cambios se aplican de inmediato, no hay ningún «Aplicar».

En el modo de intervalo, la ventana tiene este aspecto:

![Intervalo](docs/intervall-es.png)

**Idioma:** Deutsch, English, Русский, Español. De forma predeterminada, el
widget sigue el idioma de Windows. Los formatos numéricos se rigen por el idioma
elegido — en la versión inglesa aparece `28.7%`, en las demás `28,7 %`.

---

## Consumo de recursos

El widget está pensado para funcionar permanentemente sin llamar la atención. Las
cifras siguientes están medidas y recalculadas a lo largo de una semana simulada,
no estimadas.

| | |
|---|---|
| CPU en reposo | 0,00 % — no medible a lo largo de 15 segundos |
| Memoria | 3,6 MB de working set, 25 MB privados |
| Objetos GDI por redibujado | 0 |
| Redibujados | **66 por hora**, unos 1.584 al día |
| Barra de tareas / Alt+Tab | ninguna entrada |

> Para ser honestos: el working set es tan bajo porque el programa lo libera una
> vez a propósito después del primer redibujado. El valor más significativo son
> los aproximadamente 25 MB de memoria privada — esa es la necesidad básica
> habitual de una aplicación de .NET Framework, no algo que consuma este programa.

### ¿Cada cuánto se calcula y se dibuja realmente?

Como se pregunta a menudo, aquí está el desglose:

| Elemento | cambia cada | al día |
|---|---|---|
| porcentaje (un decimal) | 11 min 12 s | 129 |
| tiempo restante, cifra de los minutos | 60 s | 1.440 |
| relleno de la barra, píxeles enteros | 35 min | 41 |
| «transcurrido» desde el reinicio, cifra de las horas | 60 min | 24 |

El ritmo lo marca la cifra de los minutos del tiempo restante; aporta dos tercios
de todos los redibujados. La barra y la indicación de las horas coinciden siempre
con un cambio de minuto y por eso no cuestan **ningún** redibujado adicional.

Para que eso no se convierta en un bombardeo constante:

* Antes de cada dibujado se compara una firma del contenido de la imagen. Si no
  cambia nada visible, no pasa nada. Esta comprobación suprime alrededor del
  **88 %** de todos los despertares.
* El despertar se programa según el **siguiente cambio visible**, no según un
  ritmo rígido — con un límite inferior de 250 ms contra las ráfagas de
  despertares y un límite superior de 5 s para que el conjunto se corrija solo
  tras la suspensión o un cambio de hora.
* La parte invariable de la imagen (sombra, tarjeta, carril de la barra) está en
  una caché y solo se vuelve a calcular al cambiar el tamaño.
* La superficie de dibujo es una sección DIB que se crea una sola vez. Windows
  recibe en cada redibujado el mismo mapa de bits — sin ese truco, en una semana
  de funcionamiento pasarían varios gigabytes de objetos GDI.
* Al bloquear la sesión, el ritmo se detiene por completo.
* Mover la ventana no redibuja **absolutamente nada**.
* Siempre se ejecuta una única instancia.

---

## Varias pantallas

El widget se declara **Per-Monitor-DPI-Aware (V2)**, determina la escala de la
pantalla en la que se encuentra en cada momento y reconstruye su diseño al
cambiar de una a otra. En configuraciones mixtas — por ejemplo, una pantalla 4K
al 150 % junto a pantallas al 100 % — se mantiene así nítido al píxel en cada
pantalla, en lugar de que Windows lo reescale.

La posición guardada se comprueba al iniciar contra **todas** las pantallas, y
además mediante la suma de las superficies visibles. Una ventana que se reparte
limpiamente entre dos pantallas no cuenta, por tanto, como perdida; en cambio,
una que queda en un hueco de la disposición sí — entonces vuelve a la esquina. Al
reconectar o reordenar las pantallas se ejecuta de nuevo esa misma comprobación.

---

## Instalación

**Con instalador** — crea una entrada en el menú Inicio, aparece en la lista de
programas instalados de Windows para poder desinstalarlo y ofrece el inicio
automático. Sin permisos de administrador, es decir, sin que pregunte el Control
de cuentas de usuario.

**Portátil** — dejar el `AboVerbrauchTimer.exe` a secas en cualquier sitio y
hacer doble clic. Sin tocar el registro, sin instalación. La configuración va a
parar a `%APPDATA%\AboVerbrauchTimer\settings.ini`.

Ambos están disponibles en [Releases](../../releases).

### Comprobar la firma

Los dos archivos están firmados con un certificado a nombre de **Let's Do. – Inh.
Peter Seidl** y llevan sello de tiempo. Así puedes comprobarlo:

```bash
Get-AuthenticodeSignature .\AboVerbrauchTimer.exe | Format-List Status, SignerCertificate
```

`Status` tiene que indicar `Valid`. Además, cada release incluye un archivo
`SHA256SUMS.txt`:

```bash
Get-FileHash .\AboVerbrauchTimer.exe -Algorithm SHA256
```

### Sobre el aviso de SmartScreen

Incluso con una firma válida, Windows puede mostrar un aviso en el primer inicio.
Esto se debe a que SmartScreen construye su reputación a partir del número de
descargas — y en un programa recién publicado ese historial todavía no existe. En
caso de duda, comprueba la firma como se indica arriba y decide tú mismo. No es
una peculiaridad de este programa: le pasa a cualquier aplicación firmada que sea
nueva.

---

## Compilarlo tú mismo

El único requisito es Windows. El compilador de C# del .NET Framework forma parte
del sistema — no se instala nada ni se descarga nada de la red.

```bash
pwsh -File build.ps1
```

Para una release completa con firma, instalador y sumas de comprobación:

```bash
pwsh -File release.ps1
```

Para eso hacen falta además un certificado de firma de código, `signtool.exe` del
Windows SDK e Inno Setup 6. Sin certificado también funciona
`release.ps1 -NoSign`.

```
src/Texts.cs            tablas de textos para cuatro idiomas
src/Presets.cs          preajustes con indicación de la fuente
src/SettingsWindow.cs   ventana de configuración
src/Widget.cs           widget, dibujado, cálculo del tiempo
build.ps1               preparar recursos, generar el icono, compilar
release.ps1             compilar, firmar, empaquetar, sumas de comprobación
installer/              script de Inno Setup
assets/source/          plantillas del logotipo
```

Generar una imagen de la interfaz sin ventana — útil si cambias algo en los
textos o en el diseño:

```bash
AboVerbrauchTimer.exe --png vorschau.png --lang ru --dpi 144
AboVerbrauchTimer.exe --png-settings einstellungen.png --lang es --cycle 3
```

---

## Archivo de configuración

`%APPDATA%\AboVerbrauchTimer\settings.ini` — también se puede editar a mano
mientras el widget **no** esté en ejecución.

| Clave | Valores | Significado |
|---|---|---|
| `reserve` | 0–60 | reserva en porcentaje |
| `cycle` | 0–3 | 0 diario, 1 semanal, 2 mensual, 3 intervalo |
| `resetday` | 0–6 | día de la semana, 0 = domingo |
| `resetdayofmonth` | 1–31 | día del mes |
| `resethour` | 0–23 | hora del reinicio |
| `resetminute` | 0–59 | minuto del reinicio |
| `intervalhours` | 1–168 | duración del intervalo |
| `intervalanchor` | ticks | inicio del intervalo en curso |
| `language` | `auto`, `de`, `en`, `ru`, `es` | idioma |
| `topmost` | 0/1 | siempre en primer plano |
| `scale` | 80–160 | tamaño en porcentaje |
| `haspos`, `x`, `y` | | posición de ventana recordada |

Los números siempre se leen y se escriben con independencia de la configuración
regional, así que el archivo pasa sin cambios de un ordenador a otro.

---

## Licencia

El código fuente está bajo la **licencia MIT** — véase [LICENSE](LICENSE). Puedes
usarlo, modificarlo, distribuirlo y venderlo; la única condición es que se
conserve el aviso de copyright.

**El nombre y el logotipo de «Let's Do.» quedan excluidos** y siguen siendo
marcas protegidas. Qué significa eso en la práctica y cómo compilar tu propia
versión con tu propio logotipo está en [TRADEMARK.md](TRADEMARK.md). En resumen:
el código es de todos, la marca se queda con su titular y el programa funciona
también sin nuestro logotipo.

---

<sub>Una herramienta de [Let's Do. Media](https://lets-do.media) · Peter Seidl,
Vohburg an der Donau</sub>
