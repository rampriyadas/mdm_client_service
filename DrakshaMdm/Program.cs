using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using Topshelf;

namespace DrakshaMdm
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var rc = HostFactory.Run(
                x =>
                {
                    x.Service<TestMdmConnection>(s =>
                    {
                        s.ConstructUsing(name => new TestMdmConnection());
                        s.WhenStarted(tc => tc.Start());
                        s.WhenStopped(tc =>
                        {
                            tc.Stop();
                            ((IDisposable)tc).Dispose();
                        });
                    });
                    x.RunAsLocalSystem();

                    x.SetDescription(ConfigurationManager.AppSettings["ServiceName"]);
                    x.SetDisplayName(ConfigurationManager.AppSettings["DisplayName"]);
                    x.SetServiceName(ConfigurationManager.AppSettings["Description"]);
                });

            var exitCode = (int)Convert.ChangeType(rc, rc.GetTypeCode());
            Environment.ExitCode = exitCode;
            MdmLogger.Info($"Service exited with code: {exitCode}");

        }
    }
}



