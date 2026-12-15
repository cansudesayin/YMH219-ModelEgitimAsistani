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
            ribbonPage2 = new DevExpress.XtraBars.Ribbon.RibbonPage();
            navigationAccordion = new DevExpress.XtraBars.Navigation.AccordionControl();
            navigationAccordionViewsGroup = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            dataGridViewAccordionElement = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            dataGridViewPage = new DevExpress.XtraBars.Navigation.NavigationPage();
            editFormViewAccordionElement = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            editFormViewPage = new DevExpress.XtraBars.Navigation.NavigationPage();
            barChartViewAccordionElement = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            barChartViewPage = new DevExpress.XtraBars.Navigation.NavigationPage();
            viewNavigationFrame = new DevExpress.XtraBars.Navigation.NavigationFrame();
            ((System.ComponentModel.ISupportInitialize)ribbonControl1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)navigationAccordion).BeginInit();
            ((System.ComponentModel.ISupportInitialize)viewNavigationFrame).BeginInit();
            viewNavigationFrame.SuspendLayout();
            SuspendLayout();
            // 
            // ribbonControl1
            //
            ribbonControl1.ApplicationButtonText = "File";
            ribbonControl1.ExpandCollapseItem.Id = 0;
            ribbonControl1.Items.AddRange(new DevExpress.XtraBars.BarItem[] { ribbonControl1.ExpandCollapseItem, skinDropDownButtonItem1, skinPaletteRibbonGalleryBarItem, bciOriginalPalette, bciTrackWindowsAccentColor, bbiCustomColors, bbiCustomColors2, bciTrackWindowsAppMode });
            ribbonControl1.Location = new Point(0, 0);
            ribbonControl1.MaxItemId = 8;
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
            skinDropDownButtonItem1.Id = 1;
            skinDropDownButtonItem1.Name = "skinDropDownButtonItem1";
            // 
            // bciOriginalPalette
            // 
            bciOriginalPalette.Caption = "Original Palette";
            bciOriginalPalette.Id = 3;
            bciOriginalPalette.ImageOptions.ImageUri.Uri = "arrows/stop";
            bciOriginalPalette.Name = "bciOriginalPalette";
            // 
            // bciTrackWindowsAccentColor
            // 
            bciTrackWindowsAccentColor.Caption = "Track Window Accent Color";
            bciTrackWindowsAccentColor.Id = 4;
            bciTrackWindowsAccentColor.ImageOptions.ImageUri.Uri = "arrows/stop";
            bciTrackWindowsAccentColor.Name = "bciTrackWindowsAccentColor";
            // 
            // bbiCustomColors
            // 
            bbiCustomColors.Caption = "Custom Colors";
            bbiCustomColors.Id = 5;
            bbiCustomColors.ImageOptions.ImageUri.Uri = "arrows/stop";
            bbiCustomColors.Name = "bbiCustomColors";
            // 
            // bbiCustomColors2
            // 
            bbiCustomColors2.Caption = "Custom Colors 2";
            bbiCustomColors2.Id = 6;
            bbiCustomColors2.ImageOptions.ImageUri.Uri = "arrows/stop";
            bbiCustomColors2.Name = "bbiCustomColors2";
            // 
            // bciTrackWindowsAppMode
            // 
            bciTrackWindowsAppMode.Caption = "Track Window App Mode";
            bciTrackWindowsAppMode.Id = 7;
            bciTrackWindowsAppMode.ImageOptions.ImageUri.Uri = "arrows/stop";
            bciTrackWindowsAppMode.Name = "bciTrackWindowsAppMode";
            // 
            // skinPaletteRibbonGalleryBarItem
            // 
            skinPaletteRibbonGalleryBarItem.Caption = "skinPaletteRibbonGalleryBarItem";
            skinPaletteRibbonGalleryBarItem.Id = 8;
            skinPaletteRibbonGalleryBarItem.Name = "skinPaletteRibbonGalleryBarItem";
            // 
            // ribbonPageAppearance
            // 
            ribbonPageAppearance.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] { ribbonPageGroupAppearance, ribbonPageGroupAccentColors });
            ribbonPageAppearance.Name = "ribbonPageAppearance";
            ribbonPageAppearance.Text = "Appearance";
            // 
            // ribbonPageGroupAppearance
            // 
            ribbonPageGroupAppearance.ItemLinks.Add(skinDropDownButtonItem1);
            ribbonPageGroupAppearance.ItemLinks.Add(skinPaletteRibbonGalleryBarItem);
            ribbonPageGroupAppearance.Name = "ribbonPageGroupAppearance";
            ribbonPageGroupAppearance.Text = "Appearance";
            // 
            // ribbonPageGroupAccentColors
            // 
            ribbonPageGroupAccentColors.ItemLinks.Add(bciTrackWindowsAppMode);
            ribbonPageGroupAccentColors.ItemLinks.Add(bciOriginalPalette);
            ribbonPageGroupAccentColors.ItemLinks.Add(bciTrackWindowsAccentColor);
            ribbonPageGroupAccentColors.ItemLinks.Add(bbiCustomColors);
            ribbonPageGroupAccentColors.ItemLinks.Add(bbiCustomColors2);
            ribbonPageGroupAccentColors.Name = "ribbonPageGroupAccentColors";
            ribbonPageGroupAccentColors.Text = "Accent Colors";
            // 
            // ribbonPage2
            // 
            ribbonPage2.Name = "ribbonPage2";
            ribbonPage2.Text = "ribbonPage2";
            // 
            // navigationAccordion
            // 
            navigationAccordion.AllowItemSelection = true;
            navigationAccordion.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Hidden;
            navigationAccordion.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[] { navigationAccordionViewsGroup });
            navigationAccordion.Dock = DockStyle.Left;
            navigationAccordion.Location = new Point(0, 49);
            navigationAccordion.Margin = new Padding(2);
            navigationAccordion.Name = "navigationAccordion";
            navigationAccordion.Size = new Size(255, 751);
            navigationAccordion.TabIndex = 2;
            navigationAccordion.SelectedElementChanged += OnSelectedAccordionElementChanged;
            // 
            // navigationAccordionViewsGroup
            // 
            navigationAccordionViewsGroup.Expanded = true;
            navigationAccordionViewsGroup.Name = "navigationAccordionViewsGroup";
            navigationAccordionViewsGroup.Text = "Views";
            navigationAccordionViewsGroup.Elements.Add(dataGridViewAccordionElement);
            navigationAccordionViewsGroup.Elements.Add(editFormViewAccordionElement);
            navigationAccordionViewsGroup.Elements.Add(barChartViewAccordionElement);
            // 
            // dataGridViewAccordionElement
            // 
            dataGridViewAccordionElement.Name = "dataGridViewAccordionElement";
            dataGridViewAccordionElement.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            dataGridViewAccordionElement.Text = "Data Grid";
            // 
            // editFormViewAccordionElement
            // 
            editFormViewAccordionElement.Name = "editFormViewAccordionElement";
            editFormViewAccordionElement.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            editFormViewAccordionElement.Text = "Edit Form";
            // 
            // barChartViewAccordionElement
            // 
            barChartViewAccordionElement.Name = "barChartViewAccordionElement";
            barChartViewAccordionElement.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            barChartViewAccordionElement.Text = "Bar Chart";
            // 
            // navigationAccordionViewsGroup
            // 
            navigationAccordionViewsGroup.Expanded = true;
            navigationAccordionViewsGroup.Name = "navigationAccordionViewsGroup";
            navigationAccordionViewsGroup.Text = "Views";
            // 
            // viewNavigationFrame
            //
            viewNavigationFrame.AllowTransitionAnimation = DevExpress.Utils.DefaultBoolean.False;
            viewNavigationFrame.Controls.Add(dataGridViewPage);
            viewNavigationFrame.Controls.Add(editFormViewPage);
            viewNavigationFrame.Controls.Add(barChartViewPage);
            viewNavigationFrame.Dock = DockStyle.Fill;
            viewNavigationFrame.Location = new Point(255, 201);
            viewNavigationFrame.Name = "viewNavigationFrame";
            viewNavigationFrame.Pages.Add(dataGridViewPage);
            viewNavigationFrame.Pages.Add(editFormViewPage);
            viewNavigationFrame.Pages.Add(barChartViewPage);
            viewNavigationFrame.RibbonAndBarsMergeStyle = DevExpress.XtraBars.Docking2010.Views.RibbonAndBarsMergeStyle.Always;
            viewNavigationFrame.SelectedPage = dataGridViewPage;
            viewNavigationFrame.Size = new Size(743, 598);
            viewNavigationFrame.TabIndex = 4;
            viewNavigationFrame.Text = "navigationFrame1";
            viewNavigationFrame.QueryControl += OnNavigationFrameQueryControl;
            // 
            // dataGridViewPage
            // 
            dataGridViewPage.Caption = "navigationPage0";
            dataGridViewPage.Name = "dataGridViewPage";
            dataGridViewPage.Size = new Size(743, 598);
            // 
            // editFormViewPage
            // 
            editFormViewPage.Caption = "navigationPage1";
            editFormViewPage.Name = "editFormViewPage";
            editFormViewPage.Size = new Size(743, 598);
            // 
            // barChartViewPage
            // 
            barChartViewPage.Caption = "navigationPage21";
            barChartViewPage.Name = "barChartViewPage";
            barChartViewPage.Size = new Size(743, 598);
            // 
            // ShellForm_Accordion
            // 
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1099, 799);
            Controls.Add(viewNavigationFrame);
            Controls.Add(navigationAccordion);
            Controls.Add(ribbonControl1);
            Name = "ShellForm_Accordion";
            NavigationControl = navigationAccordion;
            NavigationControlLayoutMode = DevExpress.XtraBars.Ribbon.RibbonFormNavigationControlLayoutMode.StretchToFormTitle;
            Ribbon = ribbonControl1;
            Text = "Form1";
            ((System.ComponentModel.ISupportInitialize)ribbonControl1).EndInit();
            ((System.ComponentModel.ISupportInitialize)navigationAccordion).EndInit();
            ((System.ComponentModel.ISupportInitialize)viewNavigationFrame).EndInit();
            viewNavigationFrame.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private DevExpress.XtraBars.Ribbon.RibbonControl ribbonControl1;
        private DevExpress.XtraBars.Ribbon.RibbonPage ribbonPage2;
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
        private DevExpress.XtraBars.Navigation.AccordionControlElement navigationAccordionViewsGroup;
        private DevExpress.XtraBars.Navigation.AccordionControlElement dataGridViewAccordionElement;
        private DevExpress.XtraBars.Navigation.NavigationPage dataGridViewPage;
        private DevExpress.XtraBars.Navigation.AccordionControlElement editFormViewAccordionElement;
        private DevExpress.XtraBars.Navigation.NavigationPage editFormViewPage;
        private DevExpress.XtraBars.Navigation.AccordionControlElement barChartViewAccordionElement;
        private DevExpress.XtraBars.Navigation.NavigationPage barChartViewPage;
    }
}
