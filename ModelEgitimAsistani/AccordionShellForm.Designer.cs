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
            bsiKullanici = new DevExpress.XtraBars.BarStaticItem();
            bbiCikis = new DevExpress.XtraBars.BarButtonItem();
            bbiSifreDegistir = new DevExpress.XtraBars.BarButtonItem();
            ribbonPageGenel = new DevExpress.XtraBars.Ribbon.RibbonPage();
            ribbonPageGroupOturum = new DevExpress.XtraBars.Ribbon.RibbonPageGroup();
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
            ribbonControl1.Items.AddRange(new DevExpress.XtraBars.BarItem[] { ribbonControl1.ExpandCollapseItem, bsiKullanici, bbiSifreDegistir, bbiCikis });
            ribbonControl1.Location = new Point(0, 0);
            ribbonControl1.MaxItemId = 4;
            ribbonControl1.MdiMergeStyle = DevExpress.XtraBars.Ribbon.RibbonMdiMergeStyle.Always;
            ribbonControl1.Name = "ribbonControl1";
            ribbonControl1.Pages.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPage[] { ribbonPageGenel });
            ribbonControl1.RibbonStyle = DevExpress.XtraBars.Ribbon.RibbonControlStyle.Office2019;
            ribbonControl1.Size = new Size(1099, 201);
            ribbonControl1.ShowToolbarCustomizeItem = false;
            // 
            // bsiKullanici
            // 
            bsiKullanici.Caption = "Kullanıcı";
            bsiKullanici.Id = 1;
            bsiKullanici.Name = "bsiKullanici";
            // 
            // bbiSifreDegistir
            // 
            bbiSifreDegistir.Caption = "Şifremi Değiştir";
            bbiSifreDegistir.Id = 3;
            bbiSifreDegistir.Name = "bbiSifreDegistir";
            bbiSifreDegistir.ItemClick += OnSifreDegistirClick;
            // 
            // bbiCikis
            // 
            bbiCikis.Caption = "Çıkış Yap";
            bbiCikis.Id = 2;
            bbiCikis.Name = "bbiCikis";
            bbiCikis.ItemClick += OnCikisYapClick;
            // 
            // ribbonPageGenel
            // 
            ribbonPageGenel.Groups.AddRange(new DevExpress.XtraBars.Ribbon.RibbonPageGroup[] { ribbonPageGroupOturum });
            ribbonPageGenel.Name = "ribbonPageGenel";
            ribbonPageGenel.Text = "Genel";
            // 
            // ribbonPageGroupOturum
            // 
            ribbonPageGroupOturum.ItemLinks.Add(bsiKullanici);
            ribbonPageGroupOturum.ItemLinks.Add(bbiSifreDegistir);
            ribbonPageGroupOturum.ItemLinks.Add(bbiCikis);
            ribbonPageGroupOturum.Name = "ribbonPageGroupOturum";
            ribbonPageGroupOturum.Text = "Oturum";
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
        private DevExpress.XtraBars.BarStaticItem bsiKullanici;
        private DevExpress.XtraBars.BarButtonItem bbiCikis;
        private DevExpress.XtraBars.BarButtonItem bbiSifreDegistir;
        private DevExpress.XtraBars.Ribbon.RibbonPage ribbonPageGenel;
        private DevExpress.XtraBars.Ribbon.RibbonPageGroup ribbonPageGroupOturum;
    }
}
