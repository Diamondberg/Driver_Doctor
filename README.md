# Driver Doctor · 0.1 preview

[Скачать EXE / Download EXE](https://github.com/Diamondberg/Driver_Doctor/raw/refs/heads/main/DriverDoctor.exe) · [English](#english)

Портативная утилита для Windows 11 x64 с .NET Framework 4.8. Предварительная сборка без цифровой подписи. Исходники и скрипт сборки рядом. SHA-256 для этой сборки в [SHA256SUMS](SHA256SUMS).

## Первый запуск

1. Запустите DriverDoctor.exe без повышения прав и нажмите **Диагностика**. Красные строки показывают ненулевой код PnP. Например, отключённое вручную устройство тоже может попасть в список.
2. Подключитесь к интернету и нажмите **Искать обновления**. В списке показаны предложения службы Windows Update, настроенной на ПК. Дата INF не означает, что пакет новее или лучше установленного.
3. Нажмите **Отчёт**. В текстовом файле будут текущие таблицы, включая названия устройств и аппаратные идентификаторы. Проверьте содержимое перед передачей другим людям.
4. Кнопка **Производители** открывает официальные страницы MSI, NVIDIA и Intel. Прямой поиск в каталогах производителей пока не реализован.

## Перед установкой

Сохраните важные данные. Для экспорта и установки перезапустите приложение от имени администратора. Повторите поиск, выберите одну строку OK и нажмите **Установить выбранное**. Укажите папку на диске со свободным местом и проверьте текст подтверждения. Программа повторно проверяет идентификатор и ревизию пакета, экспортирует сторонние драйверы через PnPUtil в новую подпапку и только затем запрашивает загрузку и установку. При ошибке экспорта установка прекращается. Экспорт не заменяет образ системы и не гарантирует откат. Автоматической перезагрузки нет.

Строки «Только отчёт» заблокированы. Список разрешённых классов ограничен, прошивки и контроллеры хранения исключаются по метаданным. Фильтр зависит от качества описания пакета. В этой версии проверены фильтр и создание интерфейса. Поиск на реальном оборудовании, экспорт и установка требуют проверки. Сначала используйте режим диагностики.

## English

Portable, unsigned Windows 11 x64 preview targeting .NET Framework 4.8. Click **English**, then **Inventory**, **Check updates** and **Report**. The text report includes device names and hardware IDs. Review it before sharing. Offers come from the configured Windows Update service. Vendor links open the official sites in your browser.

Back up your data before installation. Restart as administrator, scan again, select one OK row, choose **Install selected**, pick a backup location and review the confirmation. The app checks the update ID and revision again and exports third-party drivers with PnPUtil before downloading and installing. Export failure stops installation. This is no guarantee of rollback. Reboots are manual. Firmware and storage filtering depends on package metadata. Filter checks and UI construction were tested. Live search, export and installation are pending hardware validation.

## Сборка / Build

Windows PowerShell, 64-bit .NET Framework compiler. Run from the repository root. The build runs the filter checks. The UI test constructs the form without scanning or installing drivers.

~~~powershell
.\build.ps1
(Start-Process .\DriverDoctor.exe -ArgumentList '--ui-test' -Wait -PassThru).ExitCode
~~~

[Windows Update driver metadata](https://learn.microsoft.com/en-us/windows/win32/api/wuapi/nn-wuapi-iwindowsdriverupdate) · [PnPUtil](https://learn.microsoft.com/en-us/windows-hardware/drivers/devtest/pnputil-command-syntax)
