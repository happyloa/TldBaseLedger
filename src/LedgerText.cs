using System;
using System.Collections.Generic;

namespace TldBaseLedger;

internal enum LedgerLanguage
{
    Auto, TraditionalChinese, English, German, Russian, French, Japanese, Korean, SimplifiedChinese,
    Swedish, Turkish, Norwegian, Spanish, PortuguesePortugal, PortugueseBrazil, Dutch, Finnish, Italian, Polish, Ukrainian
}

internal enum TextKey
{
    Title, Help, Search, Clear, Containers, Empty, NoResults, Select, Label, SaveLabel, Forget, Confirm,
    NoItems, Seen, Day, Panel, Text, OpenContainer, NoContainerId, NoSave, Tracked, Unreadable, Conflict, WriteFailed,
    Totals, Details, Counts, Scope
}

internal static class LedgerText
{
    private static readonly Dictionary<LedgerLanguage, string[]> Rows = new()
    {
        [LedgerLanguage.English] = Row("Base Ledger|Open a container and press {0} to track it.|Search items, labels, or places|Clear|{0} containers|No tracked containers yet.|No matches.|Select a container.|Container label|Save label|Stop tracking|Click again to confirm|No recorded items.|Last checked {0}|Day {0}|Panel|Text|Open a container first.|This container has no stable identifier.|Load a Survival save first.|Tracking {0}|The ledger could not be read.|Ledger changed on disk. Reload the save.|The ledger could not be saved.|Totals|Details|{0} types · {1} units|Counts use the last recorded contents of the containers on the left. Search narrows the totals."),
        [LedgerLanguage.TraditionalChinese] = Row("基地物資簿|打開容器後按 {0} 開始追蹤。|搜尋物品、容器名稱或地點|清除|{0} 個容器|還沒有追蹤的容器。|沒有符合的項目。|請選擇容器。|容器自訂名稱|儲存名稱|停止追蹤|再按一次確認|沒有記錄到物品。|上次確認 {0}|第 {0} 天|介面|文字|請先打開容器。|這個容器沒有穩定的識別碼。|請先載入生存存檔。|已追蹤 {0}|無法讀取物資簿。|物資簿已在外部變更，請重新載入存檔。|無法儲存物資簿。|物資統計|容器明細|共 {0} 種物資，合計 {1} 件|依左側容器最後一次記錄的內容加總。搜尋後只統計符合條件的物資。"),
        [LedgerLanguage.SimplifiedChinese] = Row("基地物资簿|打开容器后按 {0} 开始追踪。|搜索物品、容器名称或地点|清除|{0} 个容器|还没有追踪的容器。|没有匹配的项目。|请选择容器。|容器自定义名称|保存名称|停止追踪|再次点击确认|没有记录到物品。|上次确认 {0}|第 {0} 天|界面|文字|请先打开容器。|此容器没有稳定的标识符。|请先载入生存存档。|已追踪 {0}|无法读取物资簿。|物资簿已在外部更改，请重新载入存档。|无法保存物资簿。|物资统计|容器明细|共 {0} 种物资，合计 {1} 件|按左侧容器最后一次记录的内容汇总。搜索后只统计匹配的物资。"),
        [LedgerLanguage.German] = Row("Vorratsbuch|Öffne einen Behälter und drücke {0}, um ihn zu erfassen.|Gegenstände, Namen oder Orte suchen|Leeren|{0} Behälter|Noch keine Behälter erfasst.|Keine Treffer.|Wähle einen Behälter.|Name des Behälters|Name speichern|Nicht mehr erfassen|Erneut bestätigen|Keine Gegenstände erfasst.|Zuletzt geprüft: {0}|Tag {0}|Fenster|Text|Öffne zuerst einen Behälter.|Dieser Behälter hat keine stabile Kennung.|Lade zuerst einen Überlebensspielstand.|Erfasst: {0}|Das Vorratsbuch konnte nicht gelesen werden.|Vorratsbuch auf dem Datenträger geändert. Spielstand neu laden.|Das Vorratsbuch konnte nicht gespeichert werden.|Vorräte|Details|{0} Arten · {1} Stück|Letzter erfasster Inhalt der Behälter links. Die Suche grenzt die Summe ein."),
        [LedgerLanguage.Russian] = Row("Журнал запасов|Откройте контейнер и нажмите {0}, чтобы добавить его.|Поиск предметов, названий и мест|Очистить|Контейнеры: {0}|Нет отслеживаемых контейнеров.|Ничего не найдено.|Выберите контейнер.|Название контейнера|Сохранить имя|Не отслеживать|Нажмите ещё раз|Предметы не записаны.|Последняя проверка: {0}|День {0}|Панель|Текст|Сначала откройте контейнер.|У контейнера нет постоянного идентификатора.|Сначала загрузите сохранение выживания.|Отслеживается: {0}|Не удалось прочитать журнал.|Журнал изменён на диске. Загрузите сохранение заново.|Не удалось сохранить журнал.|Запасы|Подробности|Видов: {0} · Всего: {1}|Учтены последние записи по контейнерам слева с учётом поиска."),
        [LedgerLanguage.French] = Row("Registre des réserves|Ouvrez un contenant et appuyez sur {0} pour le suivre.|Chercher des objets, noms ou lieux|Effacer|{0} contenants|Aucun contenant suivi.|Aucun résultat.|Sélectionnez un contenant.|Nom du contenant|Enregistrer|Arrêter le suivi|Cliquer pour confirmer|Aucun objet enregistré.|Dernière vérification : {0}|Jour {0}|Panneau|Texte|Ouvrez d’abord un contenant.|Ce contenant n’a pas d’identifiant stable.|Chargez une partie de survie.|Contenant suivi : {0}|Impossible de lire le registre.|Le registre a changé sur le disque. Rechargez la partie.|Impossible d’enregistrer le registre.|Totaux|Détails|{0} types · {1} unités|Dernier contenu relevé dans les conteneurs à gauche. La recherche filtre les totaux."),
        [LedgerLanguage.Japanese] = Row("拠点の物資台帳|容器を開き、{0} で記録対象に追加します。|アイテム・容器名・場所を検索|クリア|容器 {0} 件|記録対象の容器はまだありません。|一致する項目がありません。|容器を選択してください。|容器の名前|名前を保存|記録を停止|もう一度押すと確定|記録されたアイテムはありません。|最終確認 {0}|{0} 日目|パネル|文字|先に容器を開いてください。|この容器には固定の識別子がありません。|サバイバルのセーブを読み込んでください。|記録対象に追加：{0}|台帳を読み込めませんでした。|台帳が外部で変更されました。セーブを読み直してください。|台帳を保存できませんでした。|物資集計|詳細|全{0}種類・合計{1}個|左の容器の最終記録を集計します。検索中は一致する物資のみを数えます。"),
        [LedgerLanguage.Korean] = Row("거점 물자 장부|보관함을 열고 {0} 키를 눌러 추적하세요.|물품, 보관함 이름 또는 장소 검색|지우기|보관함 {0}개|추적 중인 보관함이 없습니다.|검색 결과가 없습니다.|보관함을 선택하세요.|보관함 이름|이름 저장|추적 중지|다시 눌러 확인|기록된 물품이 없습니다.|마지막 확인 {0}|{0}일차|패널|글자|먼저 보관함을 여세요.|이 보관함에는 고정 식별자가 없습니다.|먼저 생존 저장 파일을 불러오세요.|추적 중: {0}|장부를 읽을 수 없습니다.|디스크에서 장부가 변경되었습니다. 저장 파일을 다시 불러오세요.|장부를 저장할 수 없습니다.|물자 합계|상세 정보|{0}종 · 총 {1}개|왼쪽 보관함의 마지막 기록을 합산합니다. 검색 시 일치하는 물자만 집계합니다."),
        [LedgerLanguage.Swedish] = Row("Förrådsbok|Öppna en behållare och tryck på {0} för att följa den.|Sök föremål, namn eller platser|Rensa|{0} behållare|Inga behållare följs ännu.|Inga träffar.|Välj en behållare.|Behållarens namn|Spara namn|Sluta följa|Klicka igen för att bekräfta|Inga sparade föremål.|Senast kontrollerad: {0}|Dag {0}|Panel|Text|Öppna en behållare först.|Behållaren saknar ett stabilt ID.|Läs in en överlevnadssparning först.|Följer {0}|Förrådsboken gick inte att läsa.|Förrådsboken har ändrats. Läs in sparningen igen.|Förrådsboken gick inte att spara.|Totalt|Detaljer|{0} typer · {1} st.|Senast registrerade innehåll i behållarna till vänster. Sökningen filtrerar summan."),
        [LedgerLanguage.Turkish] = Row("Erzak Defteri|Bir kabı aç ve izlemek için {0} tuşuna bas.|Eşya, etiket veya yer ara|Temizle|{0} kap|Henüz izlenen kap yok.|Eşleşme yok.|Bir kap seç.|Kap etiketi|Etiketi kaydet|İzlemeyi bırak|Onaylamak için tekrar tıkla|Kayıtlı eşya yok.|Son kontrol: {0}|{0}. gün|Panel|Metin|Önce bir kap aç.|Bu kabın sabit bir kimliği yok.|Önce bir Hayatta Kalma kaydı yükle.|İzleniyor: {0}|Erzak defteri okunamadı.|Defter diskte değişmiş. Kaydı yeniden yükle.|Erzak defteri kaydedilemedi.|Toplam|Ayrıntılar|{0} tür · {1} adet|Soldaki kapların son kaydı esas alınır. Arama, toplamı filtreler."),
        [LedgerLanguage.Norwegian] = Row("Lagerbok|Åpne en beholder og trykk {0} for å spore den.|Søk etter ting, navn eller steder|Tøm|{0} beholdere|Ingen beholdere spores ennå.|Ingen treff.|Velg en beholder.|Navn på beholder|Lagre navn|Stopp sporing|Klikk igjen for å bekrefte|Ingen registrerte gjenstander.|Sist sjekket: {0}|Dag {0}|Panel|Tekst|Åpne en beholder først.|Denne beholderen har ingen stabil ID.|Last inn et overlevelsesspill først.|Sporer {0}|Kunne ikke lese lagerboka.|Lagerboka er endret på disken. Last inn spillet på nytt.|Kunne ikke lagre lagerboka.|Totalt|Detaljer|{0} typer · {1} stk.|Siste registrerte innhold i beholderne til venstre. Søket filtrerer summen."),
        [LedgerLanguage.Spanish] = Row("Registro de suministros|Abre un contenedor y pulsa {0} para seguirlo.|Buscar objetos, nombres o lugares|Borrar|{0} contenedores|Aún no sigues ningún contenedor.|Sin resultados.|Selecciona un contenedor.|Nombre del contenedor|Guardar nombre|Dejar de seguir|Pulsa de nuevo para confirmar|No hay objetos registrados.|Última revisión: {0}|Día {0}|Panel|Texto|Abre un contenedor primero.|Este contenedor no tiene un identificador estable.|Carga una partida de Supervivencia.|Siguiendo: {0}|No se pudo leer el registro.|El registro cambió en el disco. Vuelve a cargar la partida.|No se pudo guardar el registro.|Totales|Detalles|{0} tipos · {1} unidades|Último registro de los contenedores de la izquierda. La búsqueda filtra los totales."),
        [LedgerLanguage.PortuguesePortugal] = Row("Registo de mantimentos|Abre um contentor e prime {0} para o acompanhar.|Pesquisar objetos, nomes ou locais|Limpar|{0} contentores|Ainda não há contentores acompanhados.|Sem resultados.|Seleciona um contentor.|Nome do contentor|Guardar nome|Parar de acompanhar|Clica novamente para confirmar|Sem objetos registados.|Última verificação: {0}|Dia {0}|Painel|Texto|Abre primeiro um contentor.|Este contentor não tem um identificador estável.|Carrega primeiro um jogo de Sobrevivência.|A acompanhar: {0}|Não foi possível ler o registo.|O registo foi alterado no disco. Recarrega o jogo.|Não foi possível guardar o registo.|Totais|Detalhes|{0} tipos · {1} unidades|Último registo dos recipientes à esquerda. A pesquisa filtra os totais."),
        [LedgerLanguage.PortugueseBrazil] = Row("Registro de suprimentos|Abra um contêiner e pressione {0} para rastreá-lo.|Buscar itens, nomes ou locais|Limpar|{0} contêineres|Nenhum contêiner rastreado.|Nenhum resultado.|Selecione um contêiner.|Nome do contêiner|Salvar nome|Parar de rastrear|Clique novamente para confirmar|Nenhum item registrado.|Última verificação: {0}|Dia {0}|Painel|Texto|Abra um contêiner primeiro.|Este contêiner não tem um identificador estável.|Carregue um jogo de Sobrevivência primeiro.|Rastreando: {0}|Não foi possível ler o registro.|O registro mudou no disco. Recarregue o jogo.|Não foi possível salvar o registro.|Totais|Detalhes|{0} tipos · {1} unidades|Último registro dos recipientes à esquerda. A busca filtra os totais."),
        [LedgerLanguage.Dutch] = Row("Voorraadboek|Open een container en druk op {0} om die te volgen.|Zoek voorwerpen, namen of locaties|Wissen|{0} containers|Er worden nog geen containers gevolgd.|Geen resultaten.|Selecteer een container.|Naam van container|Naam opslaan|Volgen stoppen|Klik opnieuw om te bevestigen|Geen voorwerpen vastgelegd.|Laatst gecontroleerd: {0}|Dag {0}|Paneel|Tekst|Open eerst een container.|Deze container heeft geen vaste ID.|Laad eerst een overlevingsspel.|Volgt {0}|Het voorraadboek kon niet worden gelezen.|Voorraadboek gewijzigd op schijf. Laad het spel opnieuw.|Het voorraadboek kon niet worden opgeslagen.|Totalen|Details|{0} soorten · {1} stuks|Laatst vastgelegde inhoud van de opslag links. Zoeken filtert de totalen."),
        [LedgerLanguage.Finnish] = Row("Varastokirja|Avaa säiliö ja aloita seuranta painamalla {0}.|Hae esineitä, nimiä tai paikkoja|Tyhjennä|{0} säiliötä|Ei seurattavia säiliöitä.|Ei tuloksia.|Valitse säiliö.|Säiliön nimi|Tallenna nimi|Lopeta seuranta|Vahvista painamalla uudelleen|Ei kirjattuja esineitä.|Tarkistettu viimeksi: {0}|Päivä {0}|Paneeli|Teksti|Avaa ensin säiliö.|Säiliöllä ei ole pysyvää tunnistetta.|Lataa ensin selviytymistallennus.|Seurannassa: {0}|Varastokirjaa ei voitu lukea.|Varastokirjaa on muutettu levyllä. Lataa tallennus uudelleen.|Varastokirjaa ei voitu tallentaa.|Yhteensä|Tiedot|{0} lajia · {1} kpl|Vasemmalla olevien säiliöiden viimeksi kirjattu sisältö. Haku rajaa summia."),
        [LedgerLanguage.Italian] = Row("Registro delle scorte|Apri un contenitore e premi {0} per seguirlo.|Cerca oggetti, nomi o luoghi|Cancella|{0} contenitori|Nessun contenitore seguito.|Nessun risultato.|Seleziona un contenitore.|Nome del contenitore|Salva nome|Smetti di seguire|Clicca ancora per confermare|Nessun oggetto registrato.|Ultimo controllo: {0}|Giorno {0}|Pannello|Testo|Apri prima un contenitore.|Questo contenitore non ha un identificatore stabile.|Carica prima un salvataggio Sopravvivenza.|Contenitore seguito: {0}|Impossibile leggere il registro.|Il registro è cambiato sul disco. Ricarica il salvataggio.|Impossibile salvare il registro.|Totali|Dettagli|{0} tipi · {1} unità|Ultima registrazione dei contenitori a sinistra. La ricerca filtra i totali."),
        [LedgerLanguage.Polish] = Row("Rejestr zapasów|Otwórz pojemnik i naciśnij {0}, aby go śledzić.|Szukaj przedmiotów, nazw lub miejsc|Wyczyść|Pojemniki: {0}|Brak śledzonych pojemników.|Brak wyników.|Wybierz pojemnik.|Nazwa pojemnika|Zapisz nazwę|Przestań śledzić|Kliknij ponownie, aby potwierdzić|Brak zapisanych przedmiotów.|Ostatnia kontrola: {0}|Dzień {0}|Panel|Tekst|Najpierw otwórz pojemnik.|Ten pojemnik nie ma stałego identyfikatora.|Najpierw wczytaj zapis trybu przetrwania.|Śledzenie: {0}|Nie można odczytać rejestru.|Rejestr został zmieniony na dysku. Wczytaj zapis ponownie.|Nie można zapisać rejestru.|Suma|Szczegóły|Rodzaje: {0} · Sztuki: {1}|Ostatni zapis pojemników po lewej. Wyszukiwanie filtruje sumy."),
        [LedgerLanguage.Ukrainian] = Row("Журнал запасів|Відкрийте контейнер і натисніть {0}, щоб додати його.|Пошук предметів, назв або місць|Очистити|Контейнери: {0}|Немає відстежуваних контейнерів.|Нічого не знайдено.|Виберіть контейнер.|Назва контейнера|Зберегти назву|Припинити відстеження|Натисніть ще раз|Предметів не записано.|Остання перевірка: {0}|День {0}|Панель|Текст|Спочатку відкрийте контейнер.|Цей контейнер не має сталого ідентифікатора.|Спочатку завантажте збереження виживання.|Відстежується: {0}|Не вдалося прочитати журнал.|Журнал змінено на диску. Завантажте збереження знову.|Не вдалося зберегти журнал.|Запаси|Докладніше|Видів: {0} · Усього: {1}|Останні записи про вміст контейнерів ліворуч з урахуванням пошуку.")
    };

    internal static string Get(LedgerLanguage language, TextKey key) =>
        Rows.TryGetValue(language, out var texts) ? texts[(int)key] : Rows[LedgerLanguage.English][(int)key];

    internal static LedgerLanguage FromGame(string value) => value.Trim().ToLowerInvariant() switch
    {
        "traditional chinese" or "chinese (traditional)" or "繁體中文" => LedgerLanguage.TraditionalChinese,
        "simplified chinese" or "chinese (simplified)" or "简体中文" => LedgerLanguage.SimplifiedChinese,
        "german" => LedgerLanguage.German,
        "russian" => LedgerLanguage.Russian,
        "french" or "french (france)" => LedgerLanguage.French,
        "japanese" => LedgerLanguage.Japanese,
        "korean" => LedgerLanguage.Korean,
        "swedish" => LedgerLanguage.Swedish,
        "turkish" => LedgerLanguage.Turkish,
        "norwegian" => LedgerLanguage.Norwegian,
        "spanish" or "spanish (spain)" => LedgerLanguage.Spanish,
        "portuguese (portugal)" or "portuguese" => LedgerLanguage.PortuguesePortugal,
        "portuguese (brazil)" or "brazilian portuguese" => LedgerLanguage.PortugueseBrazil,
        "dutch" => LedgerLanguage.Dutch,
        "finnish" => LedgerLanguage.Finnish,
        "italian" => LedgerLanguage.Italian,
        "polish" => LedgerLanguage.Polish,
        "ukrainian" => LedgerLanguage.Ukrainian,
        _ => LedgerLanguage.English
    };

    private static string[] Row(string value)
    {
        string[] row = value.Split('|');
        if (row.Length != Enum.GetValues<TextKey>().Length)
            throw new InvalidOperationException("Incomplete Base Ledger translation.");
        return row;
    }
}
