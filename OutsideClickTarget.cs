using System.Drawing;
using System.Windows.Forms;
internal static class OutsideClickTarget {
    [System.STAThread] public static void Main() {
        var window = new Form { Text = "Kiwi Outside Click Target", Bounds = new Rectangle(3760,640,224,115),
            StartPosition = FormStartPosition.Manual, TopMost = true };
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Beige };
        panel.MouseDown += delegate { panel.BackColor = Color.PaleGreen; window.Text = "Kiwi Outside Click Received"; };
        window.Controls.Add(panel);
        Application.Run(window);
    }
}
