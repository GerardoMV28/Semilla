# 🌱 Misión Botánica — La Planta que Salva el Mundo

Videojuego educativo 2D desarrollado en **Unity 2021.3.45f2** para la asignatura **Creación de Videojuegos (Recuperación 1 – Unidad 2)**.

> **Narrativa:** En un planeta gris y sin vida cae una última semilla mágica. A lo largo de tres niveles —que representan sus fases de crecimiento— deberás guiarla para germinar, proteger su brote absorbiendo los elementos esenciales y activar el flujo de savia que hará florecer al planeta entero.

---

## 🌐 Enlace al Build Web (WebGL / HTML5)

* **Build Web publicado:** *(Pendiente de publicar — pegar enlace de itch.io o GitHub Pages al generar el Build WebGL desde Unity)*

---

## 🎮 Controles

El juego utiliza un esquema unificado de **Teclado y Mouse** en los tres niveles:

| Acción | Control |
| :--- | :--- |
| Moverse (Nivel 1) / Apuntar (Nivel 2) | `A` / `D` o `←` / `→` (y Mouse en Nivel 2) |
| Saltar (Nivel 1) | `Espacio` / `W` / `↑` |
| Seleccionar raíz / munición (Nivel 2) | `1` Agua · `2` Sol · `3` Tierra (o clic en botones del HUD) |
| Disparar raíz (Nivel 2) | `Clic izquierdo` o `Espacio` |
| Intercambiar piezas (Nivel 3) | `Clic izquierdo` en dos piezas (o arrastrar) |
| Rotar conducto de savia (Nivel 3) | `Clic derecho` o tecla `R` sobre una pieza |
| Pausar / Reanudar | `Esc` o `P` |

---

## 🌿 Estructura de los 3 Niveles

### Nivel 1 – Exploración (*La Semilla*)
* **Objetivo:** Aprender los controles en un entorno seguro, cumplir 4 misiones guiadas paso a paso (moverse y recoger 3 gotas de agua, saltar obstáculos y recoger 3 rayos de sol, usar hongos elásticos y llegar al hoyo fértil) y lograr una victoria rápida (3–5 minutos).
* **Tutorial interactivo:** Indicadores de teclas sobre la semilla que reaccionan a tus acciones reales en tiempo real y checklist de misiones en pantalla.
* **Margen de error alto:** Caer en huecos comunes devuelve a la semilla a la plataforma anterior sin penalizar puntaje. Incluye una zona excepcional claramente señalizada (*Grieta de Sequía Profunda*) al final de un desvío opcional para permitir validar el estado de **Game Over** sin frustrar al jugador.

### Nivel 2 – Zona de Fuego (*El Brote*)
* **Objetivo:** Relacionar los elementos básicos que necesita una planta (**Agua**, **Sol** y **Tierra**) bajo presión moderada, evitando disparar a distractores (**Smog** y **Plaga**).
* **Comportamientos programados:** Caída vertical, zigzag senoidal y patrullaje horizontal con oleadas de dificultad creciente.
* **Munición limitada y HUD:** Contador visible de raíces restantes, selector de munición `[1] Agua / [2] Sol / [3] Tierra`, progreso hacia la meta (`10` absorciones correctas) y 3 hojas de vitalidad.
* **Mini-pausa educativa ("Recarga"):** Al disparar con la raíz incorrecta o impactar un distractor se penaliza puntaje/munición y aparece una breve tarjeta educativa explicando la respuesta correcta.
* **Victoria y derrota:** Victoria al completar los 10 elementos correctos; **Game Over** al agotar la munición o perder las 3 hojas.

### Nivel 3 – Puzzle (*La Floración*)
* **Objetivo:** Comprender el orden lógico y la relación causa-efecto del crecimiento vegetal (`Semilla → Raíz → Tallo → Hoja → Flor`) y alinear las tuberías para que la **savia** fluya desde el **Punto A (Suelo fértil)** hasta el **Punto B (Brote floral)**.
* **Mecánica:** Intercambiar piezas desordenadas y rotar los conductos. Al presionar **Probar Savia**, una animación luminosa recorre nodo por nodo con retroalimentación sonora ascendente.
* **Validación con pistas:** Si hay un error de orden o rotación, el flujo se detiene exactamente en el tramo incorrecto y muestra una pista específica de causa-efecto.
* **Sin presión de tiempo ni Game Over punitivo (Justificación):** De acuerdo con la rúbrica, el Nivel 3 se enfoca en el razonamiento lógico y no en la velocidad. Por ello **no existe temporizador de cuenta regresiva** (el tiempo solo se registra de forma informativa al finalizar) y **no se implementa un Game Over punitivo por intentos**, permitiendo experimentar libremente y reiniciar el circuito en cualquier momento desde el HUD o el menú de Pausa.

---

## 🧩 Estados del Juego y Menús

* **Splash Screen:** Pantalla inicial animada con el logotipo y título *Misión Botánica*.
* **Menú Principal:** `Jugar`, `Continuar` (habilitado cuando existe progreso guardado), `Opciones`, `Créditos` y `Salir`.
* **Estados en cada nivel:** `Jugar`, `Pausado` (Reanudar, Reiniciar, Opciones, Salir al menú), `Fin del Nivel` (puntaje, tiempo y acceso al siguiente nivel) y `Game Over` (Reintentar o Volver al menú; en Nivel 3 documentado como no punitivo).
* **Guardado de progreso:** Mediante `PlayerPrefs` (compatible con WebGL), almacenando el máximo nivel desbloqueado, puntajes máximos y niveles de volumen.

---

## 📁 Estructura del Proyecto

```text
Assets/
├── Editor/
│   └── MisionBotanicaBuilder.cs  # Constructor automático de escenas y BuildSettings
├── Resources/
│   ├── Audio/
│   │   ├── Music/       # Música original por escena (WAV)
│   │   └── SFX/         # Efectos de sonido originales (WAV)
│   └── Sprites/         # Sprites 2D planos originales (PNG)
├── Scenes/
│   ├── 00_Splash.unity
│   ├── 01_MainMenu.unity
│   ├── 02_Nivel1_Exploracion.unity
│   ├── 03_Nivel2_ZonaDeFuego.unity
│   └── 04_Nivel3_Puzzle.unity
└── Scripts/
    ├── Core/            # SaveSystem, AudioManager, GameState, SceneFlow, UIFactory
    ├── UI/              # SplashController, MainMenuController, HUD y Modales
    ├── Level1/          # Controlador de semilla 2D, tutorial interactivo y misiones
    ├── Level2/          # Shooter botánico, objetivos Agua/Sol/Tierra y recarga educativa
    └── Level3/          # Tablero de puzzle, nodos de savia y validador causa-efecto
```

---

## 🛠️ Cómo abrir y ejecutar el proyecto

1. Clona este repositorio:
   ```bash
   git clone https://github.com/GerardoMV28/Semilla.git
   ```
2. Ábrelo desde **Unity Hub** usando **Unity 2021.3.45f2** (o superior compatible 2021.3 LTS).
3. En la barra superior de Unity, ejecuta:
   **`Misión Botánica → Construir Todas las Escenas`**
   Esto configura la importación de sprites, construye/actualiza las 5 escenas en `Assets/Scenes/` y las registra en *Build Settings*.
4. Abre `Assets/Scenes/00_Splash.unity` y presiona **Play ▶**.

### Cómo compilar para WebGL (itch.io / GitHub Pages)
1. Ve a **File → Build Settings...**
2. Selecciona **WebGL** y haz clic en **Switch Platform**.
3. Verifica en **Player Settings → Publishing Settings** que **Decompression Fallback** esté activado (ya viene configurado por el builder).
4. Haz clic en **Build** y elige una carpeta fuera de `Assets` (por ejemplo `BuildWebGL`).
5. Comprime el contenido en `.zip` para **itch.io** (marcando *"This file will be played in the browser"*) o publícalo en **GitHub Pages**.

---

## 📜 Créditos y Licencias de Recursos

* **Autor / Desarrollo:** Gerardo Manzano (`@GerardoMV28`)
* **Motor y herramientas:** Unity 2021.3.45f2 (2D Core), C#, Visual Studio / VS Code.
* **Arte 2D (`Assets/Art/Sprites/`):** Sprites vectoriales planos generados originalmente para este proyecto — Licencia **CC0 1.0 (Autoría propia)**.
* **Música y Efectos de Sonido (`Assets/Audio/`):** Pistas musicales y efectos sintetizados originalmente para este proyecto — Licencia **CC0 1.0 (Autoría propia)**.
* **Tipografía:** Fuente integrada de Unity (`Arial.ttf` / UI estándar).
