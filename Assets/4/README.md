# 4 — Картинг

Сцена: `Assets/Scenes/Assignment04_Kart.unity`.

`Scripts` содержит игровые классы, `Editor` — сборщик и проверки, `Input` — действия Move и Handbrake, `Prefabs` — машину, `Materials` — материалы.

W — газ, S — тормоз, A/D — руль, Space — ручник, R — сначала. Геймпад: левый стик, нижняя кнопка.

Полные KartController, KartEngine и KartTelemetry сохранены из практик с namespace SimulationCourse. Их контрольные копии находятся в ReferenceScripts/Kart. Добавлены только помощник отрисовки HudDrawer и камера с перезапуском KartPresentation.

Кольцевая трасса использует существующие SimulationCourse.Gate, GateCourse и DroneFrameContact из Assets/3/Scripts/SimulationCourse. Поэтому при переносе только кода папки 4 в другой проект потребуются эти три общих класса и пакет Input System.

[Условие задания](https://buildin.ai/share/b4df7d13-3917-4ca0-9ab9-71fb0ea3c3d6). Подробный разбор: Docs/KartPractice.md и Docs/Разбор_кода_задания_4_Картинг.docx в корне проекта.
