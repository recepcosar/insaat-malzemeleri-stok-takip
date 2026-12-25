using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace YapiStok.UI.Ortak;

/// <summary>
/// DevExpress Türkçe ile gelmez. Kütüphanenin çeviri sınıflarını miras alıp
/// GetLocalizedString metodunu eziyoruz (override); çevirmediğimiz metinde ata sınıfın cevabı kalır.
/// </summary>
public static class Turkce
{
    public static void Uygula()
    {
        Localizer.Active = new KutuMetinleri();
        GridLocalizer.Active = new IzgaraMetinleri();
    }

    private class KutuMetinleri : Localizer
    {
        public override string Language => "Türkçe";

        public override string GetLocalizedString(StringId id) => id switch
        {
            StringId.XtraMessageBoxOkButtonText or StringId.OK => "Tamam",
            StringId.XtraMessageBoxCancelButtonText or StringId.Cancel => "Vazgeç",
            StringId.XtraMessageBoxYesButtonText => "Evet",
            StringId.XtraMessageBoxNoButtonText => "Hayır",
            StringId.DateEditToday => "Bugün",
            StringId.DateEditClear => "Temizle",
            StringId.InvalidValueText => "Geçersiz değer",
            StringId.FilterShowAll => "(Tümünü seç)",
            _ => base.GetLocalizedString(id)
        };
    }

    private class IzgaraMetinleri : GridLocalizer
    {
        public override string Language => "Türkçe";

        public override string GetLocalizedString(GridStringId id) => id switch
        {
            GridStringId.GridGroupPanelText => "Gruplamak için bir sütun başlığını buraya sürükle",
            GridStringId.MenuColumnSortAscending => "Artan sırala",
            GridStringId.MenuColumnSortDescending => "Azalan sırala",
            GridStringId.MenuColumnClearSorting => "Sıralamayı kaldır",
            GridStringId.MenuColumnGroup => "Bu sütuna göre grupla",
            GridStringId.MenuColumnUnGroup => "Gruplamayı kaldır",
            GridStringId.MenuColumnGroupBox => "Gruplama alanını göster/gizle",
            GridStringId.MenuGroupPanelShow => "Gruplama alanını göster",
            GridStringId.MenuGroupPanelHide => "Gruplama alanını gizle",
            GridStringId.MenuColumnRemoveColumn => "Sütunu gizle",
            GridStringId.MenuColumnColumnCustomization => "Sütun seç",
            GridStringId.MenuColumnBestFit => "Genişliği sığdır",
            GridStringId.MenuColumnBestFitAllColumns => "Tüm genişlikleri sığdır",
            GridStringId.MenuColumnFilterEditor => "Filtre düzenle…",
            GridStringId.MenuColumnFindFilterShow => "Arama alanını göster",
            GridStringId.MenuColumnFindFilterHide => "Arama alanını gizle",
            GridStringId.MenuColumnAutoFilterRowShow => "Filtre satırını göster",
            GridStringId.MenuColumnAutoFilterRowHide => "Filtre satırını gizle",
            GridStringId.MenuColumnClearFilter => "Filtreyi temizle",
            GridStringId.PopupFilterAll => "(Tümü)",
            GridStringId.PopupFilterCustom => "(Özel)",
            GridStringId.PopupFilterBlanks => "(Boş olanlar)",
            GridStringId.PopupFilterNonBlanks => "(Dolu olanlar)",
            _ => base.GetLocalizedString(id)
        };
    }
}
