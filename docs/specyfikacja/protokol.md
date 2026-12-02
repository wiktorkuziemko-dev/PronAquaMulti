# Protokół Komunikacyjny PronAquaMulti v1.0

> Transkrypcja dokumentu `docs/zrodla/Protokol_Komunikacyjny_PronAquaMulti_v1.0_rev3907.pdf`
> (autor: INTSOL, Warszawa, 30.11.2026) do Markdown. W razie rozbieżności rozstrzyga oryginał.
> Treść przepisana bez zmian merytorycznych; oczywiste literówki w nazwach typów poprawiono.
> Uwagi transkrypcji oznaczone są jako **[Uwaga]** – to nie jest treść oryginału.
> Pełna lista parametrów konfiguracyjnych w formie danych: [`parametry.csv`](parametry.csv).

## 1. Komunikacja

Komunikacja odbywa się przy pomocy standardu UART o parametrach **115200 bps 8N1**.

### 1.1. Opis protokołu komunikacyjnego

#### 1.1.1. Opis komunikacji

Komunikacja z modułem PronAquaMulti bazuje na klasycznym odpytywaniu (tzw. „polling”) typu
zapytanie–odpowiedź. Oznacza to, że moduł jest urządzeniem pasywnym i każda komunikacja musi
zostać zainicjowana przez urządzenie nadrzędne (np. PC). Do komunikacji został wykorzystany
standardowy protokół opracowany na wewnętrzne potrzeby firmy Intsol.

#### 1.1.2. Format nagłówka protokołu

| Nazwa | magic word | size | type | id | CRC | Password | data |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Rozmiar | 3 B | 2 B | 2 B | 1 B | 2 B | 6 B | xxx |
| Offset | 0 | 3 | 5 | 7 | 8 | 10 | 16 |

- **magic word** – znacznik początku ramki, trzy znaki ASCII: `"PMU"`.
- **size** – długość ramki w bajtach, wliczając pola: type, id, CRC, Password, data.
- **type** – kod rodzaju ramki / kod ramki odpowiedzi.
- **id** – w ramce, której odbiorcą jest Slave (ramka zapytania), jest to numer sekwencyjny
  wiadomości, określany przez nadawcę ramki (może być stały, np. 0); w ramce, której odbiorcą jest
  Master (ramka odpowiedzi), wartość ta jest równa wartości pola id ramki zapytania.
- **CRC** – suma kontrolna, wartość liczona z uwzględnieniem wszystkich pól ramki z wyłączeniem
  bajtów CRC. Zastosowanie ma algorytm CRC-CCITT (0xFFFF).
- **Password** – hasło dostępu; pole występuje jedynie w przypadku komunikacji w kierunku
  Master → Slave.

W strukturze protokołu oraz we wszystkich przesyłanych komendach zastosowana jest kolejność bajtów
**Little Endian**. Pierwszy jest mniej znaczący bajt.

> **[Uwaga]** Offsety w tabeli dotyczą ramki zapytania (z polem Password). W ramce odpowiedzi
> pole Password nie występuje, więc data zaczyna się od offsetu 10. Zakres size i CRC – patrz
> pytania 2.1–2.4 w dokumencie pytań.

### 1.2. Komendy sterujące

- **Master** – urządzenie nadrzędne (komputer PC) komunikujące się z licznikiem PronAqua.
- **Slave** – licznik PronAqua.

Każda komenda przesłana do urządzenia Slave potwierdzana jest odpowiednią komendą lub komunikatem
błędu. Ramka błędu zostaje wysłana w przypadku, gdy urządzenie nie potrafi poprawnie zinterpretować
odebranej komendy lub gdy doszło do przekłamania bitów/bajtów przesyłanych danych.

Pola danych oznaczone jako ciągi znaków ASCII powinny być terminowane znakiem spoza ASCII lub 0x00,
w przypadku gdy ciąg jest krótszy niż dedykowany dla niego obszar pamięci.

#### Zestawienie komend

| Zapytanie | Kod | Odpowiedź | Kod | DATA zapytania | DATA odpowiedzi | Rozdział |
| --- | --- | --- | --- | --- | --- | --- |
| REQ_HELLO | 0x0001 | RE_REQ_HELLO | 0x8001 | 0 B | 0 B | 1.2.1 |
| REQ_RESET | 0x0002 | RE_REQ_RESET | 0x8002 | 0 B | 0 B | 1.2.2 |
| REQ_GET_FW_DATE | 0x0003 | RE_REQ_GET_FW_DATE | 0x8003 | 0 B | 30 B | 1.2.3 |
| REQ_GET_PROT_REV | 0x0004 | RE_REQ_GET_PROT_REV | 0x8004 | 0 B | 2 B | 1.2.4 |
| – | – | ERROR_FRAME | 0xFFFF | – | 2 B | 1.2.5 |
| REQ_GET_CONF | 0x0011 | RE_REQ_GET_CONF | 0x8011 | 0–20 B | 0–1024 B | 1.2.6 |
| REQ_SET_CONF | 0x0012 | RE_REQ_SET_CONF | 0x8012 | 0–1024 B | 0 B | 1.2.6 |
| REQ_GET_TIME | 0x0013 | RE_REQ_GET_TIME | 0x8013 | 0 B | 4 B | 1.2.7 |
| REQ_SET_TIME | 0x0014 | RE_REQ_SET_TIME | 0x8014 | 4 B | 0 B | 1.2.7 |
| REQ_DEVICE_STATE | 0x0015 | RE_REQ_DEVICE_STATE | 0x8015 | 0–20 B | 0–1024 B | 1.2.8 |
| REQ_REPORT_ON_DEMAND | 0x0016 | RE_REQ_REPORT_ON_DEMAND | 0x8016 | 2 B | 2 B | 1.2.9 |
| REQ_MONITOR_GSM | 0x0017 | RE_REQ_MONITOR_GSM | 0x8017 | 0 B | 0 B | 1.2.10 |
| REQ_GET_MEASURE_REPORT | 0x0018 | RE_REQ_GET_MEASURE_REPORT | 0x8018 | 6 B | min. 22 B | 1.2.11 |
| REQ_GET_MEASURE_COUNTERS | 0x0019 | RE_REQ_GET_MEASURE_COUNTERS | 0x8019 | 0–20 B | 0–1024 B | 1.2.12 |
| REQ_SET_MEASURE_COUNTERS | 0x001A | RE_REQ_SET_MEASURE_COUNTERS | 0x801A | 0–1024 B | 0 B | 1.2.12 |
| REQ_GET_DEVICE_COUNTERS | 0x001B | RE_REQ_GET_DEVICE_COUNTERS | 0x801B | 0–20 B | 0–1024 B | 1.2.13 |
| REQ_SET_DEVICE_COUNTERS | 0x001C | RE_REQ_SET_DEVICE_COUNTERS | 0x801C | 0–1024 B | 0 B | 1.2.13 |
| REQ_UPDATE_FW | 0x0051 | RE_REQ_UPDATE_FW | 0x8051 | 8 B | 1 B | 1.2.14 |
| REQ_GET_FW_CRC | 0x0052 | RE_REQ_GET_FW_CRC | 0x8052 | 8 B | 4 B | 1.2.15 |
| REQ_GET_FW_PARAMS | 0x0053 | RE_REQ_GET_FW_PARAMS | 0x8053 | 0 B | 8 B | 1.2.16 |
| REQ_SAVE_FW_N_PACKETS | 0x0054 | RE_REQ_SAVE_FW_N_PACKETS | 0x8054 | 5–1029 B | 0 B | 1.2.17 |
| REQ_CLEAR_ALL_FW_DATA | 0x0055 | RE_REQ_CLEAR_ALL_FW_DATA | 0x8055 | 0 B | 0 B | 1.2.18 |

> **[Uwaga]** Kod odpowiedzi = kod zapytania | 0x8000.

#### 1.2.1. Ramka HELLO

Ramka powitalna. Nie wywołuje żadnej reakcji na urządzeniu. Służy do sprawdzenia poprawnej
komunikacji pomiędzy Masterem i Slavem.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_HELLO | RE_REQ_HELLO |
| Typ (pole TYPE) | 0x0001 | 0x8001 |
| Rozmiar pola DATA | 0 B | 0 B |

#### 1.2.2. Ramka RESET

Ramka resetująca licznik PronAqua.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_RESET | RE_REQ_RESET |
| Typ (pole TYPE) | 0x0002 | 0x8002 |
| Rozmiar pola DATA | 0 B | 0 B |

#### 1.2.3. Ramka Firmware Date

Ramka odczytująca wersję firmware'u.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_FW_DATE | RE_REQ_GET_FW_DATE |
| Typ (pole TYPE) | 0x0003 | 0x8003 |
| Rozmiar pola DATA | 0 B | 30 B |

Pole DATA odpowiedzi RE_REQ_GET_FW_DATE:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| SVNRev | 2 | Numer wersji rewizji na SVN-ie (1 × unsigned short) |
| Fw Date | 14 | Data kompilacji (14 bajtów w formacie ASCII) |
| Fw Time | 14 | Czas kompilacji (14 bajtów w formacie ASCII) |
| SUMA | 30 | |

#### 1.2.4. Ramka Protocol Revision

Ramka odczytująca wersję protokołu komunikacyjnego.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_PROT_REV | RE_REQ_GET_PROT_REV |
| Typ (pole TYPE) | 0x0004 | 0x8004 |
| Rozmiar pola DATA | 0 B | 2 B |

Pole DATA odpowiedzi (w oryginale opisane jako RE_REQ_GET_PROT_VER):

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| ProtocolVersion | 2 | Numer wersji protokołu (1 × unsigned short) |
| SUMA | 2 | |

**Wersja protokołu opisanego w tym dokumencie ma wartość 1.**

#### 1.2.5. Ramka Error

Ramka błędu – komenda wysyłana w przypadku wykrycia błędu w transmisji.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | – | ERROR_FRAME |
| Typ (pole TYPE) | – | 0xFFFF |
| Rozmiar pola DATA | – | 2 B |

Pole DATA:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| Error | 2 | Kod błędu (patrz niżej) |
| SUMA | 2 | |

| Kod | Znaczenie |
| --- | --- |
| 0x01 | błąd CRC |
| 0x02 | błędny rozmiar ramki |
| 0x04 | błąd dostępu do pamięci flash |
| 0x08 | błędne hasło dostępu |
| 0x10 | nieznany typ ramki |

#### 1.2.6. Ramka Configuration

Ramka wysyłająca i pobierająca parametry konfiguracyjne.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_CONF | RE_REQ_GET_CONF |
| Typ (pole TYPE) | 0x0011 | 0x8011 |
| Rozmiar pola DATA | 0–20 B | 0–1024 B |

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_SET_CONF | RE_REQ_SET_CONF |
| Typ (pole TYPE) | 0x0012 | 0x8012 |
| Rozmiar pola DATA | 0–1024 B | 0 B |

Parametry konfiguracyjne przesyłane są w blokach o następującej budowie (**ConfBlock**):

| Nazwa | Rozmiar | Opis |
| --- | --- | --- |
| Id | 2 B | Numer identyfikacyjny parametru konfiguracyjnego (unsigned short) |
| Size | 2 B | Rozmiar pola „Value” (unsigned short) |
| Value | 1+ B | Wartość danego parametru. W zależności od parametru pole to może przyjmować różne wielkości i może być różnie interpretowane |

Pole DATA zapytania REQ_GET_CONF:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| Id[0–10] | 0–20 | Tablica zawierająca numery Id parametrów żądanych w ramce odpowiedzi (tablica unsigned short) |
| SUMA | 0–20 | |

Pole DATA REQ_SET_CONF i RE_REQ_GET_CONF:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| ConfBlock[0–10] | – | Tablica bloków konfiguracyjnych zawierających wartości parametrów. W każdej ramce może znajdować się od 0 do 10 takich bloków |
| SUMA | – | |

> **[Uwaga]** „Id[0–10]” przy rozmiarze 0–20 B oznacza maksymalnie 10 identyfikatorów.

##### Zestawienie parametrów konfiguracyjnych

N oznacza numer kanału w przedziale 0–7. Typy: unsigned char = 1 B, unsigned short = 2 B,
signed short = 2 B, unsigned long = 4 B.

**Parametry ogólne**

| Id | Size | Value |
| --- | --- | --- |
| 1 | 4 | Numer seryjny urządzenia (unsigned long) |
| 2 | 6 | Kod dostępu (6 × unsigned char) |
| 3 | 2 | Numer odbiorcy (unsigned short) |
| 4 | 1 | Rodzaj anteny (unsigned char) |
| 5 | 1 | Wybór modułu i tryb jego pracy (unsigned char): 1 – SIM7080G CAT-M1; 2 – SIM7080G NB; 3 – SIM7080G CAT-M1+NB; 4 – BG770A-GL CAT-M1; 5 – BG770A-GL NB; 6 – BG770A-GL CAT-M1+NB; 7 – SIM7082G CAT-M1; 8 – SIM7082G NB; 9 – SIM7082G CAT-M1+NB |
| 6 | 4 | Kod PIN (4 × unsigned char) |
| 7 | 18 | APN nazwa (18 × ASCII) |
| 8 | 18 | APN użytkownik (18 × ASCII) |
| 9 | 18 | APN hasło (18 × ASCII) |
| 10 | 4 | Wybór pasma dla CAT-M1 w postaci mapy bitów (unsigned long): 0x01 – B3; 0x02 – B8; 0x04 – B20 |
| 11 | 4 | Wybór pasma dla NB w postaci mapy bitów (unsigned long): 0x01 – B3; 0x02 – B8; 0x04 – B20 |
| 12 | 1 | Zezwolenie na roaming (unsigned char): 0 – brak zezwolenia; 1 – zezwolenie |
| 13 | 4 | Maksymalny czas trwania pojedynczej sesji [s] (unsigned long) |
| 14 | 4 | Interwał wybudzania w trybie PSM [s] (unsigned long) |
| 15 | 4 | Interwał aktywności w trybie eDRX [s] (unsigned long) |
| 16 | 32 | URL podstawowy (32 × ASCII) |
| 17 | 32 | URL rezerwowy (32 × ASCII) |
| 18 | 32 | MQTT URL (32 × ASCII) |
| 19 | 2 | MQTT Port (unsigned short) |
| 20 | 32 | MQTT Client ID (32 × ASCII) |
| 21 | 32 | MQTT Username (32 × ASCII) |
| 22 | 32 | MQTT Password (32 × ASCII) |
| 23 | 32 | MQTT Sent Topic (32 × ASCII) |
| 24 | 1 | Wybór protokołu (unsigned char): 1 – TCP; 2 – HTTPS; 3 – MQTT; 4 – FTP; 5 – SFTP |
| 25 | 1 | Wybór formatu danych w raporcie (unsigned char): 1 – Bin (protokół własny V12); 2 – JSON; 3 – CSV; 4 – XML |
| 26 | 32 | Klucz szyfrowania AES (32 × unsigned char) |
| 27 | 4 | Czas na stabilizację wejścia sabotażu otwarcia pokrywy [s] (unsigned long) |
| 28 | 2 | Wartość kalibracyjna temperatury [°C] (signed short) |
| 29 | 50 | Symbol (50 × ASCII) |

**Parametry kanału N (Id = podstawa + N × 1000, N = 0–7)**

Wspólne listy wartości używane niżej:

- *Aktywność sygnalizacji alarmu:* 0 – brak aktywności; 1 – sygnalizacja wywołania alarmu;
  2 – sygnalizacja odwołania alarmu; 3 – sygnalizacja wywołania i odwołania alarmu.
- *Kierunek sygnalizacji alarmu:* 0 – wywołanie alarmu przy narastaniu, odwołanie przy opadaniu;
  1 – wywołanie alarmu przy opadaniu, odwołanie przy narastaniu.

| Podstawa Id | Size | Value |
| --- | --- | --- |
| 1001 | 1 | Typ wejścia kanału N (unsigned char): 0 – nieaktywne; 1 – cyfrowe impulsowe; 2 – cyfrowe binarne; 3 – analogowe 2,5 V; 4 – analogowe 10 V; 5 – analogowe 4–20 mA |
| 1002 | 1 | Tryb pracy dla wejścia impulsowego kanału N (unsigned char): 0 – podstawowy; 1 – sprzężony zliczanie: impulsy do przodu, impulsy do tyłu; 2 – sprzężony zliczanie: impulsy, kierunek poziom wysoki inkrementacja; 3 – sprzężony zliczanie: impulsy, kierunek poziom niski inkrementacja |
| 1003 | 2 | Minimalna długość impulsu dla wejścia impulsowego kanału N [ms] (unsigned short) |
| 1004 | 1 | Dziesiętny mnożnik wagi impulsu dla wejścia impulsowego kanału N (unsigned char): 0 – ×1; 1 – ×10; 2 – ×100; 3 – ×1000 |
| 1005 | 2 | Czas braku impulsów dla wejścia impulsowego kanału N [min] (unsigned short) |
| 1006 | 1 | Poziom przełączania wejścia binarnego kanału N [100 mV] (unsigned char) |
| 1007 | 1 | Aktywność sygnalizacji przejścia wejścia binarnego kanału N: 0 – brak; 1 – na stan wysoki; 2 – na stan niski; 3 – na stan wysoki i niski |
| 1008 | 2 | Czas na stabilizację nowego stanu wejścia binarnego kanału N [ms] (unsigned short) |
| 1009 | 2 | Czas martwy od momentu włączenia czujnika do rozpoczęcia odczytu dla wejścia analogowego 2,5 V kanału N [ms] (unsigned short) |
| 1010 | 2 | Wartość progu wywołania 1 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1011 | 2 | Wartość progu odwołania 1 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1012 | 2 | Wartość progu wywołania 2 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1013 | 2 | Wartość progu odwołania 2 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) **[Uwaga: w oryginale „ms” – INTSOL potwierdziło literówkę]** |
| 1014 | 2 | Wartość progu wywołania 3 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1015 | 2 | Wartość progu odwołania 3 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1016 | 2 | Wartość progu wywołania 4 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1017 | 2 | Wartość progu odwołania 4 alarmu dla wejścia analogowego 2,5 V kanału N [mV] (unsigned short) |
| 1018 | 1 | Aktywność sygnalizacji alarmu 1 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1019 | 1 | Aktywność sygnalizacji alarmu 2 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1020 | 1 | Aktywność sygnalizacji alarmu 3 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1021 | 1 | Aktywność sygnalizacji alarmu 4 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1022 | 1 | Kierunek sygnalizacji alarmu 1 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1023 | 1 | Kierunek sygnalizacji alarmu 2 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1024 | 1 | Kierunek sygnalizacji alarmu 3 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1025 | 1 | Kierunek sygnalizacji alarmu 4 dla wejścia analogowego 2,5 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1026 | 2 | Czas martwy od momentu włączenia czujnika do rozpoczęcia odczytu dla wejścia analogowego 10 V kanału N [ms] (unsigned short) |
| 1027 | 2 | Wartość progu wywołania 1 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1028 | 2 | Wartość progu odwołania 1 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1029 | 2 | Wartość progu wywołania 2 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1030 | 2 | Wartość progu odwołania 2 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1031 | 2 | Wartość progu wywołania 3 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1032 | 2 | Wartość progu odwołania 3 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1033 | 2 | Wartość progu wywołania 4 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1034 | 2 | Wartość progu odwołania 4 alarmu dla wejścia analogowego 10 V kanału N [mV] (unsigned short) |
| 1035 | 1 | Aktywność sygnalizacji alarmu 1 dla wejścia analogowego 10 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1036 | 1 | Aktywność sygnalizacji alarmu 2 dla wejścia analogowego 10 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1037 | 1 | Aktywność sygnalizacji alarmu 3 dla wejścia analogowego 10 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1038 | 1 | Aktywność sygnalizacji alarmu 4 dla wejścia analogowego 10 V kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1039 | 1 | Kierunek sygnalizacji alarmu 1 dla wejścia analogowego 10 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1040 | 1 | Kierunek sygnalizacji alarmu 2 dla wejścia analogowego 10 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1041 | 1 | Kierunek sygnalizacji alarmu 3 dla wejścia analogowego 10 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1042 | 1 | Kierunek sygnalizacji alarmu 4 dla wejścia analogowego 10 V kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1043 | 2 | Czas martwy od momentu włączenia czujnika do rozpoczęcia odczytu dla wejścia analogowego 4–20 mA kanału N [ms] (unsigned short) |
| 1044 | 2 | Maksymalny czas stabilizacji prądu dla wejścia analogowego 4–20 mA kanału N [ms] (unsigned short) |
| 1045 | 1 | Procentowa granica wahań prądu dla wejścia analogowego 4–20 mA kanału N [%] (unsigned char) |
| 1046 | 2 | Wartość progu wywołania 1 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1047 | 2 | Wartość progu odwołania 1 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1048 | 2 | Wartość progu wywołania 2 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1049 | 2 | Wartość progu odwołania 2 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1050 | 2 | Wartość progu wywołania 3 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1051 | 2 | Wartość progu odwołania 3 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1052 | 2 | Wartość progu wywołania 4 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1053 | 2 | Wartość progu odwołania 4 alarmu dla wejścia analogowego 4–20 mA kanału N [mA] (unsigned short) |
| 1054 | 1 | Aktywność sygnalizacji alarmu 1 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1055 | 1 | Aktywność sygnalizacji alarmu 2 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1056 | 1 | Aktywność sygnalizacji alarmu 3 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1057 | 1 | Aktywność sygnalizacji alarmu 4 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *aktywność sygnalizacji alarmu* |
| 1058 | 1 | Kierunek sygnalizacji alarmu 1 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1059 | 1 | Kierunek sygnalizacji alarmu 2 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1060 | 1 | Kierunek sygnalizacji alarmu 3 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1061 | 1 | Kierunek sygnalizacji alarmu 4 dla wejścia analogowego 4–20 mA kanału N (unsigned char) – *kierunek sygnalizacji alarmu* |
| 1062 | 1 | Flaga wykorzystania trybu izolowanego dla wejścia impulsowego kanału N [ms] (unsigned char) **[Uwaga: jednostka [ms] przy fladze – prawdopodobnie błąd w oryginale; nowy w rev3907]** |

> **[Uwaga]** Razem: 29 parametrów ogólnych + 8 × 62 parametry kanałów = 525 parametrów (od rev3907; wcześniej 517).
> Przykład: typ wejścia kanału 0 ma Id 1001, kanału 7 – Id 8001.

#### 1.2.7. Ramka Time

Ramka wysyłająca i pobierająca aktualny czas.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_TIME | RE_REQ_GET_TIME |
| Typ (pole TYPE) | 0x0013 | 0x8013 |
| Rozmiar pola DATA | 0 B | 4 B |

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_SET_TIME | RE_REQ_SET_TIME |
| Typ (pole TYPE) | 0x0014 | 0x8014 |
| Rozmiar pola DATA | 4 B | 0 B |

Pole DATA RE_REQ_GET_TIME i REQ_SET_TIME:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| Time | 4 | Czas – timestamp (1 × unsigned long) |
| SUMA | 4 | |

#### 1.2.8. Ramka Device State

Ramka pobierająca stan urządzenia.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_DEVICE_STATE | RE_REQ_DEVICE_STATE |
| Typ (pole TYPE) | 0x0015 | 0x8015 |
| Rozmiar pola DATA | 0–20 B | 0–1024 B |

Parametry przesyłane są w blokach **ConfBlock** o takiej samej budowie jak w ramce Configuration
(Id 2 B, Size 2 B, Value). Zapytanie zawiera tablicę do 10 numerów Id (unsigned short), odpowiedź
od 0 do 10 bloków ConfBlock.

> **[Uwaga]** W oryginale opisy pól DATA noszą nazwy REQ_GET_DEVICE_STATE / RE_REQ_GET_DEVICE_STATE.
> Numery Id stanu urządzenia są niezależne od numerów Id parametrów konfiguracyjnych.
> Lista w formie danych: [`stan-urzadzenia.csv`](stan-urzadzenia.csv).

| Id | Size | Value |
| --- | --- | --- |
| 1 | 1 | Poziom sygnału GSM (unsigned char) |
| 2 | 1 | Kod błędu komunikacji GSM (unsigned char) |
| 3 | 1 | Stan modułu GSM (w oryginale: unsigned short przy Size 1): 1 – wyłączony; 2 – włączony, niezarejestrowany w sieci; 3 – włączony, zarejestrowany w sieci |
| 4 | 20 | ICCID (20 × unsigned char) |
| 5 | 15 | IMSI (15 × unsigned char) |
| 6 | 15 | IMEI (15 × unsigned char) |
| 7 | 4 | Numer pasma pracy modułu GSM (unsigned long) |
| 8 | 4 | Cell ID (unsigned long) |
| 9 | 4 | Czas od ostatniego resetu [s] (unsigned long) |
| 10 | 1 | Przyczyna ostatniego resetu (unsigned char) |
| 11 | 2 | Napięcie baterii zasilającej przy obciążeniu [mV] (unsigned short) |
| 12 | 1 | Źródło zasilania (unsigned char): 1 – bateria wewnętrzna; 2 – Battery Pack; 3 – Power Pack, zasilanie z AKU; 4 – Power Pack, zasilanie sieciowe |
| 13 | 2 | Napięcie stabilizowane [mV] (unsigned short) |
| 14 | 1 | Stan sabotażu (unsigned char): 0 – brak; 1 – otwarcie pokrywki |
| 15 | 1 | Aktualna temperatura [°C] (signed char) |
| 16 | 2 | Czas do wyłączenia trybu „Monitor GSM” [s] (unsigned short) – nowy w rev3907 |

#### 1.2.9. Ramka Report On Demand

Ramka generująca raport na żądanie.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_REPORT_ON_DEMAND | RE_REQ_REPORT_ON_DEMAND |
| Typ (pole TYPE) | 0x0016 | 0x8016 |
| Rozmiar pola DATA | 2 B | 2 B |

| Pole | Rozmiar [B] | Jednostka | Opis |
| --- | --- | --- | --- |
| Delay (zapytanie) | 2 | s | Opóźnienie wysłania raportu na żądanie (unsigned short) |
| Report ID (odpowiedź) | 2 | – | ID raportu na żądanie (unsigned short) |

#### 1.2.10. Ramka Monitor GSM

Ramka uruchamiająca monitor GSM.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_MONITOR_GSM | RE_REQ_MONITOR_GSM |
| Typ (pole TYPE) | 0x0017 | 0x8017 |
| Rozmiar pola DATA | 0 B | 0 B |

> **[Uwaga]** Protokół nie opisuje ramki zatrzymującej monitor GSM.

#### 1.2.11. Ramka Measure Report

Ramka pobierająca zapamiętane dane pomiarowe.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_MEASURE_REPORT | RE_REQ_GET_MEASURE_REPORT |
| Typ (pole TYPE) | 0x0018 | 0x8018 |
| Rozmiar pola DATA | 6 B | min. 18 B |

Pole DATA REQ_GET_MEASURE_REPORT:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| Day Index | 4 | Numer indeksu dnia pomiarowego (unsigned long) |
| Start Minute Index | 2 | Numer minuty dnia, od której następuje żądanie przesłania danych (unsigned short) |
| SUMA | 6 | |

Pole DATA RE_REQ_GET_MEASURE_REPORT (rev3907):

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| Day Table Size | 4 | Liczba dni pomiarowych mieszczących się w pamięci urządzenia (w oryginale: unsigned short przy rozmiarze 4 B) – nowe w rev3907 |
| Day Index | 4 | Numer indeksu w tablicy dni pomiarowych odczytanego raportu (w oryginale: unsigned short przy rozmiarze 4 B) |
| Day Buff Size | 4 | Liczba minutowych zarejestrowanych raportów w danym dniu pomiarowym (unsigned long) |
| Time | 4 | Czas dnia pomiarowego – północ danej doby pomiarowej w formacie Epoch (unsigned long) |
| Input type | 1 | Typ wejścia kanału (unsigned char): 0 – nieaktywne; 1 – cyfrowe impulsowe; 2 – cyfrowe binarne; 3 – analogowe 2,5 V; 4 – analogowe 10 V; 5 – analogowe 4–20 mA |
| Channel Nb | 1 | Numer kanału (1–8) (unsigned char) |
| Report Number | 4 | Liczba raportów minutowych przesyłanych w danej ramce (unsigned long) |
| RepBlock[Report Number] | – | Bloki danych raportów |
| SUMA | 22 + bloki | |

Day Index w zapytaniu: numer indeksu w tablicy dni pomiarowych żądanego raportu, od 0 do DayTableSize − 1.

> **[Uwaga]** W oryginale SUMA = 18 B i „Min. 18 bajtów”, ale pola nagłówka sumują się do 22 B
> (doszło pole Day Table Size). Program przyjmuje nagłówek 22 B – patrz `docs/decyzje.md`.

Bloki **RepBlock**:

| Typ wejścia | Pola |
| --- | --- |
| Impulsowe | Minute index (2 B, unsigned short – numer minuty dnia); Counter (4 B, signed long – wartość licznika) |
| Binarne | Minute index (2 B); State (1 B, unsigned char: 0 – stan niski, 1 – stan wysoki) |
| Analogowe | Minute index (2 B); Stab Status (1 B: 0 – błąd stabilizacji, 1 – stabilizacja poprawna); Stab Time (2 B, signed short, ms); Min Value (2 B, signed short); Max Value (2 B, signed short); Mean Value (2 B, signed short) |

> **[Uwaga]** Zapytanie nie zawiera numeru kanału, a odpowiedź opisuje jeden kanał (Channel Nb).
> Nie opisano, jak pobrać dane pozostałych kanałów.
> Rozmiar bloku nieaktywnego kanału (typ 0) nie jest określony. Patrz `docs/decyzje.md`.

#### 1.2.12. Ramka Measure Counters

Ramka wysyłająca i pobierająca liczniki pomiarowe.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_MEASURE_COUNTERS | RE_REQ_GET_MEASURE_COUNTERS |
| Typ (pole TYPE) | 0x0019 | 0x8019 |
| Rozmiar pola DATA | 0–20 B | 0–1024 B |

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_SET_MEASURE_COUNTERS | RE_REQ_SET_MEASURE_COUNTERS |
| Typ (pole TYPE) | 0x001A | 0x801A |
| Rozmiar pola DATA | 0–1024 B | 0 B |

Liczniki przesyłane są w blokach **ConfBlock** (Id 2 B, Size 2 B, Value). Zapytanie GET zawiera
tablicę do 10 numerów Id; REQ_SET_MEASURE_COUNTERS i RE_REQ_GET_MEASURE_COUNTERS – od 0 do 10 bloków.
Lista w formie danych: [`liczniki-pomiarowe.csv`](liczniki-pomiarowe.csv).

| Id | Size | Value |
| --- | --- | --- |
| 101 + N × 100 | 4 | Licznik impulsów kanału N (signed long), N = 0–7 |

> **[Uwaga]** Id liczników: 101, 201, …, 801 – krok 100, inaczej niż w parametrach konfiguracyjnych (krok 1000).

#### 1.2.13. Ramka Device Counters

Ramka wysyłająca i pobierająca liczniki wewnętrzne urządzenia.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_DEVICE_COUNTERS | RE_REQ_GET_DEVICE_COUNTERS |
| Typ (pole TYPE) | 0x001B | 0x801B |
| Rozmiar pola DATA | 0–20 B | 0–1024 B |

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_SET_DEVICE_COUNTERS | RE_REQ_SET_DEVICE_COUNTERS |
| Typ (pole TYPE) | 0x001C | 0x801C |
| Rozmiar pola DATA | 0–1024 B | 0 B |

Budowa pola DATA jak w ramce Measure Counters. Lista w formie danych: [`liczniki-urzadzenia.csv`](liczniki-urzadzenia.csv).

| Id | Size | Value |
| --- | --- | --- |
| 1 | 4 | Licznik raportów wygenerowanych (unsigned long) |
| 2 | 4 | Licznik raportów wysłanych (unsigned long) |
| 3 | 4 | Licznik włączeń modułu GSM (unsigned long) |
| 4 | 4 | Licznik poprawnych komunikacji przez moduł GSM (unsigned long) |
| 5 | 4 | Licznik nieudanych komunikacji przez moduł GSM (unsigned long) |
| 6 | 4 | Licznik sesji komunikacji przez moduł GSM (unsigned long) |
| 7 | 4 | Licznik czasu włączenia modułu GSM [s] (unsigned long) |
| 8 | 4 | Licznik energii pobranej z baterii wewnętrznej [μAh] (unsigned long) |
| 9 | 4 | Licznik energii pobranej z baterii zewnętrznej [μAh] (unsigned long) |

#### 1.2.14. Ramka Firmware Update

Ramka wysyłająca rozkaz rozpoczęcia wymiany firmware'u.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_UPDATE_FW | RE_REQ_UPDATE_FW |
| Typ (pole TYPE) | 0x0051 | 0x8051 |
| Rozmiar pola DATA | 8 B | 1 B |

Pole DATA REQ_UPDATE_FW:

| Parametr | Rozmiar [B] | Jednostka | Opis |
| --- | --- | --- | --- |
| Size | 4 | B | Rozmiar firmware'u do zaktualizowania (1 × unsigned long) |
| CRC | 4 | – | Suma kontrolna wyliczona z firmware'u do zaktualizowania algorytmem CRC-32 (wielomian 0x04C11DB7) (1 × unsigned long) |
| SUMA | 8 | | |

Pole DATA RE_REQ_UPDATE_FW:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| Error | 1 | Status poprawności danych: 0 – dane poprawne; 1 – niepoprawne dane |
| SUMA | 1 | |

#### 1.2.15. Ramka Firmware CRC

Ramka pobierająca sumę kontrolną z przesłanych danych nowego firmware'u. Suma kontrolna liczona
jest z danych umieszczonych w pamięci flash w zadanym rozmiarze.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_FW_CRC | RE_REQ_GET_FW_CRC |
| Typ (pole TYPE) | 0x0052 | 0x8052 |
| Rozmiar pola DATA | 8 B | 4 B |

Pole DATA REQ_GET_FW_CRC:

| Parametr | Rozmiar [B] | Jednostka | Opis |
| --- | --- | --- | --- |
| Start Address | 4 | B | Adres, od którego ma być liczona suma kontrolna (1 × unsigned long) |
| Stop Address | 4 | B | Adres, do którego ma być liczona suma kontrolna (1 × unsigned long) |
| SUMA | 8 | | |

Pole DATA RE_REQ_GET_FW_CRC:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| CRC | 4 | Suma kontrolna wyliczona algorytmem CRC-32 (wielomian 0x04C11DB7) (1 × unsigned long) |
| SUMA | 4 | |

#### 1.2.16. Ramka Firmware Params

Ramka pobierająca informację o parametrach firmware'u możliwego do przesłania do urządzenia.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_GET_FW_PARAMS | RE_REQ_GET_FW_PARAMS |
| Typ (pole TYPE) | 0x0053 | 0x8053 |
| Rozmiar pola DATA | 0 B | 8 B |

Pole DATA RE_REQ_GET_FW_PARAMS (w oryginale opisane jako RE_REQ_GET_FW_CRC):

| Parametr | Rozmiar [B] | Jednostka | Opis |
| --- | --- | --- | --- |
| Packet Size | 4 | B | Rozmiar pakietu danych (1 × unsigned long) |
| Packet Number | 4 | – | Liczba pakietów danych możliwa do przesłania (1 × unsigned long) |
| SUMA | 8 | | |

#### 1.2.17. Ramka Firmware Packet N-size

Ramka wysyłająca większą liczbę pakietów danych firmware'u.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_SAVE_FW_N_PACKETS | RE_REQ_SAVE_FW_N_PACKETS |
| Typ (pole TYPE) | 0x0054 | 0x8054 |
| Rozmiar pola DATA | 5–1029 B | 0 B |

Pole DATA REQ_SAVE_FW_N_PACKETS:

| Parametr | Rozmiar [B] | Opis |
| --- | --- | --- |
| PacketNb | 4 | Numer pakietu danych (pierwszy pakiet oznaczony jest numerem 0) (1 × unsigned long) |
| PacketAmount | 1 | Liczba pakietów przesyłanych w ramce, w zakresie 0–16 (1 × unsigned char) |
| Fw Data[0–192] | 0–1024 | Dane pakietu |
| SUMA | 5–1029 | |

#### 1.2.18. Ramka Clear All Firmware Data

Ramka czyszcząca bufor tymczasowy bootloadera.

| | Zapytanie | Odpowiedź |
| --- | --- | --- |
| Nazwa komendy | REQ_CLEAR_ALL_FW_DATA | RE_REQ_CLEAR_ALL_FW_DATA |
| Typ (pole TYPE) | 0x0055 | 0x8055 |
| Rozmiar pola DATA | 0 B | 0 B |
