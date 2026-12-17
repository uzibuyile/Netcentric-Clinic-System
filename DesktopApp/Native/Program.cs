using System;
using System.Windows.Forms;

namespace ReservoirHillsClinic
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.AddMessageFilter(new ActivityFilter());
            while (true)
            {
                using (var login = new AuthForm())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        break;
                    using (var workspace = new WorkspaceForm(login.SignedInUser))
                        Application.Run(workspace);
                }
            }
        }
    }

    internal sealed class ActivityFilter : IMessageFilter
    {
        public bool PreFilterMessage(ref Message message)
        {
            if (DesktopSession.User != null && (message.Msg == 0x100 || message.Msg == 0x201 || message.Msg == 0x204 || message.Msg == 0x207))
                DesktopSession.Touch();
            return false;
        }
    }
}
