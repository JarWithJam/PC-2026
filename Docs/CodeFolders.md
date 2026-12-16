# Расположение кода

Код разложен по папкам 1 (пушка), 2 (кукурузник), 3 (дрон). Имена классов, пространства имён, содержимое всех 45 C#-файлов и GUID их `.meta` сохранены. Сцены, префабы и настройки физики не изменялись.

Общие утилиты `DownloadedModelIntegration`, `PracticeConformance` и `PackageScriptIntegration` находятся в `Assets/Editor`. Сборщики используют прежние пути материалов, моделей и префабов: перенос затронул только код.

В старых Word-разборах могут использоваться прежние пути файлов; соответствие приведено ниже.

| Прежний путь | Новый путь |
| --- | --- |
| `Assets/Editor/AssignmentPlayVerification.cs` | `Assets/1/Editor/AssignmentPlayVerification.cs` |
| `Assets/Editor/AssignmentProjectBuilder.cs` | `Assets/1/Editor/AssignmentProjectBuilder.cs` |
| `Assets/Editor/AssignmentVerification.cs` | `Assets/1/Editor/AssignmentVerification.cs` |
| `Assets/Editor/DownloadedModelIntegration.cs` | `Assets/Editor/DownloadedModelIntegration.cs` |
| `Assets/Editor/PracticeConformance.cs` | `Assets/Editor/PracticeConformance.cs` |
| `Assets/Scripts/CannonController.cs` | `Assets/1/Scripts/CannonController.cs` |
| `Assets/Scripts/Projectile.cs` | `Assets/1/Scripts/Projectile.cs` |
| `Assets/Scripts/QuadraticDrag.cs` | `Assets/1/Scripts/QuadraticDrag.cs` |
| `Assets/Scripts/ShootingStats.cs` | `Assets/1/Scripts/ShootingStats.cs` |
| `Assets/Scripts/Target.cs` | `Assets/1/Scripts/Target.cs` |
| `Assets/Scripts/TargetSpawner.cs` | `Assets/1/Scripts/TargetSpawner.cs` |
| `Assets/Scripts/TrajectoryRenderer.cs` | `Assets/1/Scripts/TrajectoryRenderer.cs` |
| `Assets/Assignment02/Editor/CornDusterBuilder.cs` | `Assets/2/Editor/CornDusterBuilder.cs` |
| `Assets/Assignment02/Editor/CornDusterPlayVerification.cs` | `Assets/2/Editor/CornDusterPlayVerification.cs` |
| `Assets/Assignment02/Editor/CornDusterVerification.cs` | `Assets/2/Editor/CornDusterVerification.cs` |
| `Assets/Assignment02/Scripts/Aerodynamics.cs` | `Assets/2/Scripts/Aerodynamics.cs` |
| `Assets/Assignment02/Scripts/Engine.cs` | `Assets/2/Scripts/Engine.cs` |
| `Assets/Assignment02/Scripts/PlaneController.cs` | `Assets/2/Scripts/PlaneController.cs` |
| `Assets/Assignment02/Scripts/PlaneFollowCamera.cs` | `Assets/2/Scripts/PlaneFollowCamera.cs` |
| `Assets/Assignment02/Scripts/PlaneHUD.cs` | `Assets/2/Scripts/PlaneHUD.cs` |
| `Assets/Assignment02/Scripts/TailAerodynamics.cs` | `Assets/2/Scripts/TailAerodynamics.cs` |
| `Assets/Assignment02/Scripts/WingAerodynamics.cs` | `Assets/2/Scripts/WingAerodynamics.cs` |
| `Assets/DronePractice/Editor/DronePracticeBuilder.cs` | `Assets/3/Editor/DronePracticeBuilder.cs` |
| `Assets/DronePractice/Editor/DronePracticePlayVerification.cs` | `Assets/3/Editor/DronePracticePlayVerification.cs` |
| `Assets/DronePractice/Editor/DronePracticePreview.cs` | `Assets/3/Editor/DronePracticePreview.cs` |
| `Assets/DronePractice/Editor/DronePracticeVerification.cs` | `Assets/3/Editor/DronePracticeVerification.cs` |
| `Assets/DronePractice/Scripts/DroneLift.cs` | `Assets/3/Scripts/DroneLift.cs` |
| `Assets/DronePractice/Scripts/DroneManualAltitude.cs` | `Assets/3/Scripts/DroneManualAltitude.cs` |
| `Assets/DronePractice/Scripts/DronePracticeCamera.cs` | `Assets/3/Scripts/DronePracticeCamera.cs` |
| `Assets/DronePractice/Scripts/DronePracticeHUD.cs` | `Assets/3/Scripts/DronePracticeHUD.cs` |
| `Assets/DronePractice/Scripts/DronePracticeSession.cs` | `Assets/3/Scripts/DronePracticeSession.cs` |
| `Assets/DronePractice/Scripts/DroneRotorVisuals.cs` | `Assets/3/Scripts/DroneRotorVisuals.cs` |
| `Assets/DronePractice/Scripts/GimblLock.cs` | `Assets/3/Scripts/GimblLock.cs` |
| `Assets/DronePractice/Scripts/SimulationCourse/DroneAutoLevel.cs` | `Assets/3/Scripts/SimulationCourse/DroneAutoLevel.cs` |
| `Assets/DronePractice/Scripts/SimulationCourse/DroneFrameContact.cs` | `Assets/3/Scripts/SimulationCourse/DroneFrameContact.cs` |
| `Assets/DronePractice/Scripts/SimulationCourse/DroneLift.cs` | `Assets/3/Scripts/SimulationCourse/DroneLift.cs` |
| `Assets/DronePractice/Scripts/SimulationCourse/DroneManualAttitude.cs` | `Assets/3/Scripts/SimulationCourse/DroneManualAttitude.cs` |
| `Assets/DronePractice/Scripts/SimulationCourse/Gate.cs` | `Assets/3/Scripts/SimulationCourse/Gate.cs` |
| `Assets/DronePractice/Scripts/SimulationCourse/GateCourse.cs` | `Assets/3/Scripts/SimulationCourse/GateCourse.cs` |
| `Assets/PackageLecture/Editor/PackageScriptIntegration.cs` | `Assets/Editor/PackageScriptIntegration.cs` |
| `Assets/PackageLecture/Scripts/FlightForceDisplay.cs` | `Assets/2/Scripts/PracticeSource/FlightForceDisplay.cs` |
| `Assets/PackageLecture/Scripts/Force.cs` | `Assets/2/Scripts/PracticeSource/Force.cs` |
| `Assets/PackageLecture/Scripts/ForceVisualizer.cs` | `Assets/2/Scripts/PracticeSource/ForceVisualizer.cs` |
| `Assets/PackageLecture/Scripts/QuadricDrag.cs` | `Assets/1/Scripts/PracticeSource/QuadricDrag.cs` |
| `Assets/PackageLecture/Scripts/TrajectoryRenderer.cs` | `Assets/1/Scripts/PracticeSource/TrajectoryRenderer.cs` |


## Картинг — 16 декабря 2026 года

Добавлена папка `Assets/4`: пять игровых C#-файлов в Scripts и три редакторских в Editor, а также Input, Materials и Prefabs. Три полных класса взяты из практик с namespace SimulationCourse. Новая сцена — `Assets/Scenes/Assignment04_Kart.unity`; разбор — [KartPractice.md](KartPractice.md). Кольцевая трасса повторно использует Gate, GateCourse и DroneFrameContact из `Assets/3/Scripts/SimulationCourse`. Код папок 1–3 и общие редакторские утилиты сохранены.
