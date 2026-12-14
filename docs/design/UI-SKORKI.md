# Skórki PC · D105

## Audyt wejściowy

W UI 14 plików importuje UnityEngine.UI. BootMenu składa uGUI w Build, pozycjonuje Label w jednostkach projektu, kopiuje UiPalette do static readonly i ma własne tło. StartMenuOptions dostarcza opcje startu. AboutPanel buduje tekst licencji. PcSettingsPanel tworzy wiersze, segmenty i podgląd w kodzie, ma pending, Apply i Cancel. PcSettingsTexts przechowuje treść. UiFonts dostarcza kroje, UiViewport przelicza safe area i skalę.

FullMapView łączy uGUI (Trip, CargoOffers, OfferStatus) z rysowaniem mapy. NavigationService publikuje TripIds i TripLabels, NavStreamFollower asynchronicznie kwalifikuje oferty. RequestTrip ma skutki w grze. Pulpit firmy z inwentarza nie ma samodzielnego odpowiednika w tej gałęzi.

DrivingHud.Desktop buduje DesktopStrip, MainRow i ExtendedRow z ręcznymi wektorami oraz wielkościami tekstu. HudLayout odpowiada za geometrię. HudTexts w Input/Display/HudModel.cs buforuje napisy. Zachować warunkowe przypisania i kolory alarmów. CabDisplays używa DisplayCanvas, DisplayPalette i osobnych layoutów przyrządów. Skórka interfejsu nie powinna przemalowywać fizycznej deski.

Game.Gameplay zależy od Game.UI. Widoki dostają dane i delegaty, bez zależności odwrotnej. EditMode ma referencję do Game.Editor, bez bezpośredniej referencji do Game.UI.
