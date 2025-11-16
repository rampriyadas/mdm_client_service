using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace DrakshaMdm
{
    public class TestMdmConnection : IDisposable
    {

        private readonly TimeSpan _interval = TimeSpan.FromSeconds(5);
        private CancellationTokenSource _cts;
        private Task _workerTask;

        public TestMdmConnection()
        {
            MdmLogger.Info("TestMdmConnection instance created");
        }

        public void Dispose()
        {
            Stop();
            _cts?.Dispose();
        }

        public void Start()
        {
            if (_cts != null) return;

            _cts = new CancellationTokenSource();
            _workerTask = Task.Run(() => WorkerLoop(_cts.Token));
            MdmLogger.Info("MDM worker loop started");
        }

        public void Stop()
        {
            _cts?.Cancel();
            try { _workerTask?.Wait(); } catch { MdmLogger.Error("Error while stopping MDM worker"); }
            MdmLogger.Info("MDM worker loop stopped");
        }

        private async Task WorkerLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                bool success = await SendDetailsAsync(token);
                if (success)
                {
                    try
                    {
                        await Task.Delay(_interval, token);
                    }
                    catch (TaskCanceledException) { break; }
                }
                else
                {
                    MdmLogger.Warn("Fuction SendDetailsAsync failed, Retrying with back off");
                    await Task.Delay(1000, token);
                }
            }
        }

        private async Task<bool> SendDetailsAsync(CancellationToken token)
        {
            try
            {
               
                Console.WriteLine("It is working ! ..... {0}", DateTime.Now);
                return true;
            }
            catch (Exception ex)
            {
                MdmLogger.Error($"Fuction SendDetailsAsync failed: {ex.Message}");
                return false;
            }
        }
    }
}
