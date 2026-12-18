using DevExpress.Dialogs.Core.Localization;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace ModelEgitimAsistani.Views.Ortak
{
    /// <summary>
    /// DevExpress bileşenlerinin kendi içindeki İngilizce yazıları (arama paneli, Evet/Hayır düğmeleri...)
    /// Türkçeleştirilir. Her yerelleştirici, DevExpress'in soyut Localizer sınıflarından KALITIMLA türetilir
    /// ve yalnızca bildiği metinleri değiştirir; diğerleri için taban sınıfa bırakır.
    /// </summary>
    public static class TurkceYerellestirme
    {
        public static void Uygula()
        {
            GridLocalizer.Active = new TurkceGridYerellestirici();
            Localizer.Active = new TurkceEditorYerellestirici();
            DialogsLocalizer.Active = new TurkceDialogYerellestirici();   // klasör seçme penceresi (Colab'a Aktar)
        }

        sealed class TurkceGridYerellestirici : GridLocalizer
        {
            public override string GetLocalizedString(GridStringId id) => id switch
            {
                GridStringId.FindControlFindButton => "Ara",
                GridStringId.FindControlClearButton => "Temizle",
                GridStringId.FindNullPrompt => "Kayıtlarda ara...",
                GridStringId.GridGroupPanelText => "Gruplamak için bir sütun başlığını buraya sürükleyin",
                _ => base.GetLocalizedString(id),
            };
        }

        sealed class TurkceEditorYerellestirici : Localizer
        {
            public override string GetLocalizedString(StringId id) => id switch
            {
                StringId.XtraMessageBoxYesButtonText => "Evet",
                StringId.XtraMessageBoxNoButtonText => "Hayır",
                StringId.XtraMessageBoxOkButtonText => "Tamam",
                StringId.XtraMessageBoxCancelButtonText => "İptal",
                _ => base.GetLocalizedString(id),
            };
        }

        sealed class TurkceDialogYerellestirici : DialogsLocalizer
        {
            public override string GetLocalizedString(DialogsStringId id) => id switch
            {
                DialogsStringId.OkButtonText => "Tamam",
                DialogsStringId.CancelButtonText => "İptal",
                DialogsStringId.MakeNewFolderButtonText => "Yeni Klasör",
                DialogsStringId.NewFolderButtonText => "Yeni Klasör",
                DialogsStringId.NewFolderText => "Yeni Klasör",
                DialogsStringId.FolderBrowserDialogDefaultTitle => "Klasör Seçin",
                DialogsStringId.NewStyleFolderBrowserFileNameLabelText => "Klasör:",
                DialogsStringId.InvalidFolderNameMessage => "Klasör adı geçerli değil.",
                DialogsStringId.WideFolderBrowserInvalidFolderLocation => "Bu konum bu uygulamayla açılamıyor.",
                DialogsStringId.EmptyViewText => "Bu klasör boş.",
                _ => base.GetLocalizedString(id),
            };
        }
    }
}
