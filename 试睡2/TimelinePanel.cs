using System.Windows.Forms;

namespace 试睡2
{
    // ちらつかない Panel
    // （Panel の機能を全部引き継いで、少しだけ設定を変えたもの）
    public class TimelinePanel : Panel
    {
        public TimelinePanel()
        {
            DoubleBuffered = true;   // ちらつき防止
            ResizeRedraw = true;     // サイズが変わったら描き直す
        }
    }
}
