using System;
using clinic_management_web;

internal static class Program
{
    private static int Main()
    {
        try
        {
            Console.WriteLine("Notification batch processed: " + NotificationExecutionService.RunCycle());
            return 0;
        }
        catch (Exception ex)
        {
            ErrorLogger.Log(ex, "Clinic.Worker");
            Console.Error.WriteLine("The clinic notification batch failed. Review the protected application log.");
            return 1;
        }
    }
}
