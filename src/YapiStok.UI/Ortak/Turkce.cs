using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;
using DevExpress.XtraPrinting.Localization;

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
        PreviewLocalizer.Active = new OnizlemeMetinleri();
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

    private class OnizlemeMetinleri : PreviewLocalizer
    {
        public override string Language => "Türkçe";

        public override string GetLocalizedString(PreviewStringId id) => id switch
        {
            PreviewStringId.PreviewForm_Caption => "Önizleme",
            PreviewStringId.SB_PageOfPages => "Sayfa {0} / {1}",
            PreviewStringId.RibbonPreview_PageGroup_Document => "Belge",
            PreviewStringId.RibbonPreview_PageGroup_Print or PreviewStringId.RibbonPreview_Print_Caption => "Yazdır",
            PreviewStringId.RibbonPreview_PrintDirect_Caption => "Hızlı yazdır",
            PreviewStringId.RibbonPreview_Customize_Caption => "Seçenekler",
            PreviewStringId.RibbonPreview_PageGroup_PageSetup => "Sayfa düzeni",
            PreviewStringId.RibbonPreview_Scale_Caption => "Ölçek",
            PreviewStringId.RibbonPreview_PageMargins_Caption => "Kenar boşlukları",
            PreviewStringId.RibbonPreview_PageOrientation_Caption => "Yön",
            PreviewStringId.RibbonPreview_PaperSize_Caption => "Kâğıt boyutu",
            PreviewStringId.RibbonPreview_PageGroup_Navigation => "Gezinme",
            PreviewStringId.RibbonPreview_Find_Caption => "Bul",
            PreviewStringId.RibbonPreview_Thumbnails_Caption => "Küçük resimler",
            PreviewStringId.RibbonPreview_DocumentMap_Caption => "Yer imleri",
            PreviewStringId.RibbonPreview_HighlightEditingFields_Caption => "Düzenlenebilir alanlar",
            PreviewStringId.RibbonPreview_ShowFirstPage_Caption => "İlk sayfa",
            PreviewStringId.RibbonPreview_ShowPrevPage_Caption => "Önceki sayfa",
            PreviewStringId.RibbonPreview_ShowNextPage_Caption => "Sonraki sayfa",
            PreviewStringId.RibbonPreview_ShowLastPage_Caption => "Son sayfa",
            PreviewStringId.RibbonPreview_PageGroup_Zoom or PreviewStringId.RibbonPreview_Zoom_Caption => "Yakınlaştırma",
            PreviewStringId.RibbonPreview_ZoomIn_Caption => "Yakınlaştır",
            PreviewStringId.RibbonPreview_ZoomOut_Caption => "Uzaklaştır",
            PreviewStringId.RibbonPreview_MultiplePages_Caption => "Çok sayfa",
            PreviewStringId.RibbonPreview_PageGroup_Background => "Arka plan",
            PreviewStringId.RibbonPreview_FillBackground_Caption => "Sayfa rengi",
            PreviewStringId.RibbonPreview_Watermark_Caption => "Filigran",
            PreviewStringId.RibbonPreview_PageGroup_Export => "Dışa aktar",
            PreviewStringId.RibbonPreview_ExportFile_Caption => "Dosyaya aktar",
            PreviewStringId.RibbonPreview_SendFile_Caption => "E-posta ile gönder",
            PreviewStringId.RibbonPreview_Open_Caption => "Aç",
            PreviewStringId.RibbonPreview_Save_Caption => "Kaydet",
            PreviewStringId.RibbonPreview_PageGroup_Close or PreviewStringId.RibbonPreview_ClosePreview_Caption => "Kapat",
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
