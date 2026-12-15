using DevExpress.XtraEditors;
using ModelEgitimAsistani.Infrastructure;

namespace ModelEgitimAsistani.Views
{
    public partial class BarChartView : XtraUserControl
    {
        public BarChartView()
        {
            InitializeComponent();
        }

        public BarChartView(ICommonDataService dataService) : this()
        {
            chartDataBindingSource.DataSource = dataService.GetOrders();
        }
    }
}
