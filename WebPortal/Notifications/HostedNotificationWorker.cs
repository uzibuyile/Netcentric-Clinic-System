using System;
using System.Configuration;
using System.Threading;
using System.Web.Hosting;
using clinic_management_web.Notifications.Email;

namespace clinic_management_web
{
    public static class NotificationExecutionService
    {
        private static readonly object StatusLock = new object ();
        private static string lastConfigurationFailure;
        public static int RunCycle()
        {
            NotificationOutbox.Maintenance();
            string reason;
            if (!EmailSenderFactory.IsReady(out reason))
            {
                lock (StatusLock)
                {
                    if (!string.Equals(reason, lastConfigurationFailure, StringComparison.Ordinal))
                    {
                        ErrorLogger.Log(new InvalidOperationException(reason), "Notifications.WaitingForConfiguration");
                        lastConfigurationFailure = reason;
                    }
                }

                return 0;
            }

            lock (StatusLock)
            {
                lastConfigurationFailure = null;
            }

            return NotificationOutbox.ProcessBatch(100);
        }
    }

    public sealed class HostedNotificationWorker : IRegisteredObject
    {
        private static readonly object StartLock = new object ();
        private static HostedNotificationWorker instance;
        private readonly Action executeCycle;
        private readonly Action<IRegisteredObject> unregister;
        private readonly Timer timer;
        private int registered;
        private int running;
        private int stopping;
        private HostedNotificationWorker(Action executeCycle, Action<IRegisteredObject> register, Action<IRegisteredObject> unregister, bool startTimer)
        {
            this.executeCycle = executeCycle;
            this.unregister = unregister;
            timer = new Timer(Tick, null, Timeout.Infinite, Timeout.Infinite);
            try
            {
                register(this);
                registered = 1;
                if (startTimer)
                {
                    timer.Change(TimeSpan.Zero, TimeSpan.FromSeconds(60));
                }
            }
            catch
            {
                timer.Dispose();
                Unregister();
                throw;
            }
        }

        public static void Start()
        {
            if (string.Equals(ConfigurationManager.AppSettings["HostedNotificationWorkerEnabled"], "false", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            lock (StartLock)
            {
                if (instance != null)
                {
                    return;
                }

                try
                {
                    instance = new HostedNotificationWorker(() => NotificationExecutionService.RunCycle(), HostingEnvironment.RegisterObject, HostingEnvironment.UnregisterObject, true);
                }
                catch (Exception exception)
                {
                    ErrorLogger.Log(exception, "HostedNotificationWorker.Start");
                }
            }
        }

        private void Tick(object state)
        {
            if (Volatile.Read(ref stopping) != 0 || Interlocked.CompareExchange(ref running, 1, 0) != 0)
            {
                return;
            }

            try
            {
                if (Volatile.Read(ref stopping) == 0)
                {
                    executeCycle();
                }
            }
            catch (Exception exception)
            {
                ErrorLogger.Log(exception, "HostedNotificationWorker.Tick");
            }
            finally
            {
                Volatile.Write(ref running, 0);
                if (Volatile.Read(ref stopping) != 0)
                {
                    Unregister();
                }
            }
        }

        public void Stop(bool immediate)
        {
            Interlocked.Exchange(ref stopping, 1);
            timer.Dispose();
            if (immediate || Volatile.Read(ref running) == 0)
            {
                Unregister();
            }
        }

        private void Unregister()
        {
            if (Interlocked.Exchange(ref registered, 0) == 0)
            {
                return;
            }

            try
            {
                unregister(this);
            }
            catch (Exception exception)
            {
                ErrorLogger.Log(exception, "HostedNotificationWorker.Stop");
            }
        }
    }
}
