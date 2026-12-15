namespace ModelEgitimAsistani
{
    partial class AccordionShellForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            ribbonControl1 = new DevExpress.XtraBars.Ribbon.RibbonControl();
            skinDropDownButtonItem1 = new DevExpress.XtraBars.SkinDropDownButtonItem();
            bciOriginalPalette = new DevExpress.XtraBars.BarCheckItem();
            bciTrackWindowsAccentColor = new DevExpress.XtraBars.BarCheckItem();
            bbiCustomColors = new DevExpress.XtraBars.BarButtonItem();
            bbiCustomColors2 = new DevExpress.XtraBars.BarButtonItem();
            bciTrackWindowsAppMode = new DevExpress.XtraBars.BarCheckItem();
            skinPaletteRibbonGalleryBarItem = new DevExpress.XtraBars.SkinPaletteRibbonGalleryBarItem();
            ribbonPageAppearance = new DevExpress.XtraBars.Ribbon.RibbonPage();
            ribbonPageGroupAppearance = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            ribbonPageGroupAccentColors = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
            navigationAccordion = new DevExpress.XtraBars.Navigation.AccordionControl();
            viewNavigationFrame = new DevExpress.XtraBars.Navigation.NavigationFrame();
            ((System.ComponentModel.ISupportInitialize)ribbonControl1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)navigationAccordion).BeginInit();
            ((System.ComponentModel.ISupportInitialize)viewNavigationFrame).BeginInit();
            SuspendLayout();
            //
            // ribbonControl1
            //
            ribbonControl1.ApplicationButtonText = "Dosya";
            ribbonControl1.ExpandCollapseItem.Id = 0;
            ribbonControl1.Items.AddRange(new DevExpress.XtraBars.BarItem[] { ribbonControl1.ExpandCollapseItem, skinDropDownButtonItem1, skinPaletteRibbonGalleryBarItem, bciOriginalPalette, bciTrackWindowsAccentColor, bbiCustomColors, bbiCustomColors2, bciTrackWindowsAppMode });
            ribbonControl1.Location = new Point(0, 0);
            ribbonControl1.MaxItemId = 9;
            ribbonControl1.MdiMergeStyle = DevExpress.XtraBars.Ribbon.RibbonMdiMergeStyle.Always;
            ribbonControl1.Name = "ribbonControl1";
            ribbonControl1.Pages.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPage[] { ribbonPageAppearance });
            ribbonControl1.RibbonStyle = DevExpress.XtraBars.Ribbon.RibbonControlStyle.Office2019;
            ribbonControl1.Size = new Size(1099, 201);
            ribbonControl1.ShowToolbarCustomizeItem = false;
            //
            // skinDropDownButtonItem1
            //
            skinDropDownButtonItem1.ActAsDropDown = true;
            skinDropDownButtonItem1.ButtonStyle = DevExpress.XtraBars.BarButtonStyle.DropDown;
            skinDropDownButtonItem1.Caption = "Tema";
            skinDropDownButtonItem1.Id = 1;
            skinDropDownButtonItem1.Name = "skinDropDownButtonItem1";
            //
            // bciOriginalPalette
            //
            bciOriginalPalette.Caption = "Orijinal Palet";
            bciOriginalPalette.Id = 3;
            bciOriginalPalette.ImageOptions.ImageUri.Uri = "arrows/stop";
            bciOriginalPalette.Name = "bciOriginalPalette";
            //
            // bciTrackWindowsAccentColor
            //
            bciTrackWindowsAccentColor.Caption = "Windows Vurgu Rengini Kullan";
            bciTrackWindowsAccentColor.Id = 4;
            bciTrackWindowsAccentColor.ImageOptions.ImageUri.Uri = "arrows/stop";
            bciTrackWindowsAccentColor.Name = "bciTrackWindowsAccentColor";
            //
            // bbiCustomColors
            //
            bbiCustomColors.Caption = "Özel Renk";
            bbiCustomColors.Id = 5;
            bbiCustomColors.ImageOptions.ImageUri.Uri = "arrows/stop";
            bbiCustomColors.Name = "bbiCustomColors";
            //
            // bbiCustomColors2
            //
            bbiCustomColors2.Caption = "Özel Renk 2";
            bbiCustomColors2.Id = 6;
            bbiCustomColors2.ImageOptions.ImageUri.Uri = "arrows/stop";
            bbiCustomColors2.Name = "bbiCustomColors2";
            //
            // bciTrackWindowsAppMode
            //
            bciTrackWindowsAppMode.Caption = "Windows Açık/Koyu Modunu Kullan";
            bciTrackWindowsAppMode.Id = 7;
            bciTrackWindowsAppMode.ImageOptions.ImageUri.Uri = "arrows/stop";
            bciTrackWindowsAppMode.Name = "bciTrackWindowsAppMode";
            //
            // skinPaletteRibbonGalleryBarItem
            //
            skinPaletteRibbonGalleryBarItem.Caption = "Renk Paleti";
            skinPaletteRibbonGalleryBarItem.Id = 8;
            skinPaletteRibbonGalleryBarItem.Name = "skinPaletteRibbonGalleryBarItem";
            //
            // ribbonPageAppearance
            //
            ribbonPageAppearance.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] { ribbonPageGroupAppearance, ribbonPageGroupAccentColors });
            ribbonPageAppearance.Name = "ribbonPageAppearance";
            ribbonPageAppearance.Text = "Görünüm";
            //
            // ribbonPageGroupAppearance
            //
            ribbonPageGroupAppearance.ItemLinks.Add(skinDropDownButtonItem1);
            ribbonPageGroupAppearance.ItemLinks.Add(skinPaletteRibbonGalleryBarItem);
            ribbonPageGroupAppearance.Name = "ribbonPageGroupAppearance";
            ribbonPageGroupAppearance.Text = "Tema";
            //
            // ribbonPageGroupAccentColors
            //
            ribbonPageGroupAccentColors.ItemLinks.Add(bciTrackWindowsAppMode);
            ribbonPageGroupAccentColors.ItemLinks.Add(bciOriginalPalette);
            ribbonPageGroupAccentColors.ItemLinks.Add(bciTrackWindowsAccentColor);
            ribbonPageGroupAccentColors.ItemLinks.Add(bbiCustomColors);
            ribbonPageGroupAccentColors.ItemLinks.Add(bbiCustomColors2);
            ribbonPageGroupAccentColors.Name = "ribbonPageGroupAccentColors";
            ribbonPageGroupAccentColors.Text = "Vurgu Renkleri";
            //
            // navigationAccordion
            //
            navigationAccordion.AllowItemSelection = true;
            navigationAccordion.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Auto;
            navigationAccordion.Dock = DockStyle.Left;
            navigationAccordion.Location = new Point(0, 49);
            navigationAccordion.Margin = new Padding(2);
            navigationAccordion.Name = "navigationAccordion";
            navigationAccordion.Size = new Size(255, 751);
            navigationAccordion.TabIndex = 2;
            navigationAccordion.SelectedElementChanged += OnSelectedAccordionElementChanged;
            //
            // viewNavigationFrame
            //
            viewNavigationFrame.AllowTransitionAnimation = DevExpress.Utils.DefaultBoolean.False;
            viewNavigationFrame.Dock = DockStyle.Fill;
            viewNavigationFrame.Location = new Point(255, 201);
            viewNavigationFrame.Name = "viewNavigationFrame";
            viewNavigationFrame.RibbonAndBarsMergeStyle = DevExpress.XtraBars.Docking2010.Views.RibbonAndBarsMergeStyle.Always;
            viewNavigationFrame.Size = new Size(743, 598);
            viewNavigationFrame.TabIndex = 4;
            viewNavigationFrame.Text = "viewNavigationFrame";
            viewNavigationFrame.QueryControl += OnNavigationFrameQueryControl;
            //
            // AccordionShellForm
            //
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1099, 799);
            Controls.Add(viewNavigationFrame);
            Controls.Add(navigationAccordion);
            Controls.Add(ribbonControl1);
            Name = "AccordionShellForm";
            NavigationControl = navigationAccordion;
            NavigationControlLayoutMode = DevExpress.XtraBars.Ribbon.RibbonFormNavigationControlLayoutMode.StretchToFormTitle;
            Ribbon = ribbonControl1;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Yapay Zekâ Destekli Model Eğitim Asistanı";
            ((System.ComponentModel.ISupportInitialize)ribbonControl1).EndInit();
            ((System.ComponentModel.ISupportInitialize)navigationAccordion).EndInit();
            ((System.ComponentModel.ISupportInitialize)viewNavigationFrame).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private DevExpress.XtraBars.Ribbon.RibbonControl ribbonControl1;
        private DevExpress.XtraBars.Navigation.AccordionControl navigationAccordion;
        private DevExpress.XtraBars.Navigation.NavigationFrame viewNavigationFrame;
        private DevExpress.XtraBars.SkinDropDownButtonItem skinDropDownButtonItem1;
        private DevExpress.XtraBars.SkinPaletteRibbonGalleryBarItem skinPaletteRibbonGalleryBarItem;
        private DevExpress.XtraBars.Ribbon.RibbonPage ribbonPageAppearance;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup ribbonPageGroupAppearance;
        private DevExpress.XtraBars.BarCheckItem bciOriginalPalette;
        private DevExpress.XtraBars.BarCheckItem bciTrackWindowsAccentColor;
        private DevExpress.XtraBars.BarButtonItem bbiCustomColors;
        private DevExpress.XtraBars.BarButtonItem bbiCustomColors2;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup ribbonPageGroupAccentColors;
        private DevExpress.XtraBars.BarCheckItem bciTrackWindowsAppMode;
    }
}
