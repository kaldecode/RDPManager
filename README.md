# RDPManager

Menedżer połączeń RDP dla **Windows** i **Linux**: lista zapisanych serwerów,
edycja ustawień i połączenie jednym kliknięciem.

> Status: wczesny szkielet (v0.1). Aplikacja zapisuje połączenia i uruchamia
> systemowego klienta RDP, ale nie ma jeszcze przechowywania haseł ani sesji
> osadzonych w oknie aplikacji.

## Jak to działa

| System  | Klient RDP                                                      | Jak jest uruchamiany                        |
|---------|-----------------------------------------------------------------|---------------------------------------------|
| Windows | `mstsc.exe` (wbudowany)                                         | tymczasowy plik `.rdp` otwierany przez mstsc |
| Linux   | FreeRDP: `sdl-freerdp3`, `xfreerdp3` albo `xfreerdp` (pierwszy znaleziony) | parametry wiersza poleceń (`/v:`, `/u:`, `/size:` …) |

Na Linuksie trzeba zainstalować FreeRDP, np. na Ubuntu/Debianie:

```bash
sudo apt install freerdp3-sdl   # albo freerdp3-x11 / freerdp2-x11
```

`sdl-freerdp3` jest preferowany, bo pyta o hasło w oknie. `xfreerdp` pyta w terminalu,
więc po uruchomieniu aplikacji z menu może nie dać się zalogować.

Połączenia są zapisywane w pliku JSON:

- Windows: `%APPDATA%\RDPManager\connections.json`
- Linux: `~/.config/RDPManager/connections.json`

## Stos technologiczny

- [.NET 10](https://dotnet.microsoft.com/) (LTS)
- [Avalonia UI 12](https://avaloniaui.net/) – jeden interfejs dla Windows i Linuksa
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) – wzorzec MVVM
- xUnit v3 – testy

## Struktura repozytorium

```
src/RDPManager.Core/        logika bez UI: model połączenia, zapis JSON, uruchamianie klientów RDP
src/RDPManager.App/         aplikacja desktopowa (Avalonia)
tests/RDPManager.Core.Tests testy jednostkowe
.github/workflows/ci.yml    CI: build, testy i paczki dla win-x64 i linux-x64
```

## Budowanie

Wymagany .NET SDK 10.

```bash
dotnet build RDPManager.slnx
dotnet test --solution RDPManager.slnx
dotnet run --project src/RDPManager.App
```

Samodzielna paczka (jeden plik, bez instalowania .NET):

```bash
dotnet publish src/RDPManager.App -c Release -r win-x64   --self-contained -p:PublishSingleFile=true
dotnet publish src/RDPManager.App -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true
```

CI buduje obie paczki przy każdym pushu i PR; są do pobrania jako artefakty w zakładce Actions.

## Hasła

Na razie hasła nie są zapisywane: mstsc i FreeRDP pytają o nie same. Plan na kolejny etap:
Windows Credential Manager na Windowsie i Secret Service (libsecret) na Linuksie.

## Pomysły na kolejne kroki

- bezpieczne przechowywanie haseł (patrz wyżej)
- grupy/foldery na liście, wyszukiwanie
- import/eksport plików `.rdp`
- brama RD Gateway, przekierowanie dysków i drukarek
- instalatory (MSI/winget, AppImage/Flatpak/.deb)

## Licencja

Do ustalenia – zobacz [LICENSE](LICENSE).
