using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace DrakshaMdm
{
    public class TestMdmConnection : IDisposable
    {

        private readonly TimeSpan _interval = TimeSpan.FromMinutes(5);
        private CancellationTokenSource _cts;
        private Task _workerTask;
        private readonly object _startStopLock = new object();
        public TestMdmConnection()
        {
            MdmLogger.Info("TestMdmConnection instance created.");
        }

        public void Dispose()
        {
            Stop();
        }

        public bool Start()
        {
            lock (_startStopLock)
            {
                if (_cts != null) return false;
                _cts = new CancellationTokenSource();
                _workerTask = Task.Run(() => WorkerLoop(_cts.Token), _cts.Token);
                MdmLogger.Info("MDM worker loop started.");
            }
            return true;
        }

        public bool Stop()
        {
            CancellationTokenSource ctsToDispose = null;
            Task taskToWait = null;

            lock (_startStopLock)
            {
                if (_cts == null) return false;
                ctsToDispose = _cts;
                taskToWait = _workerTask;
                _cts = null;
                _workerTask = null;
            }
            ctsToDispose.Cancel();
            try
            {
                taskToWait?.Wait();
                return true;
            }
            catch (AggregateException ae)
            {
                ae.Handle(ex =>
                {
                    if (ex is TaskCanceledException || ex is OperationCanceledException)
                        return true;
                    MdmLogger.Error($"Error while stopping MDM worker: {ex.Message}");
                    return false;
                });
                return true;
            }
            catch (Exception ex)
            {
                MdmLogger.Error($"Unexpected error while stopping MDM worker: {ex.Message}");
                return true;
            }
            finally
            {
                ctsToDispose.Dispose();
                MdmLogger.Info("MDM worker loop stopped.");
                
            }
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
                    catch (TaskCanceledException)
                    {
                        break;
                    }
                }
                else
                {
                    MdmLogger.Warn("Function SendDetailsAsync failed, Retrying with back off.");

                    try
                    {
                        await Task.Delay(10000, token);
                    }
                    catch (TaskCanceledException)
                    {
                        break;
                    }
                }
            }
        }

        private async Task<bool> SendDetailsAsync(CancellationToken token)
        {
            var timeoutCts = new CancellationTokenSource();
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(2));
            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, timeoutCts.Token);

            try
            {
                /* MdmLogger.Info("Fetching softwares started.");
                 SoftwareService softwareService = new SoftwareService();*/

                MdmLogger.Info("Locking service started.");
                LockService lockService = new LockService();

                

                /*return await Task.Run(() => softwareService.GetInstalledSoftware(linkedCts.Token), linkedCts.Token); */
                return lockService.LockFolder(@"C:\DrakshaMdm"); 
            }
            catch (OperationCanceledException) when (timeoutCts.Token.IsCancellationRequested)
            {

                MdmLogger.Error("SendDetailsAsync timed out after 10 minutes.");
                return false;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                MdmLogger.Info("SendDetailsAsync cancelled due to shutdown.");
                return false;
            }
            catch (Exception ex)
            {
                MdmLogger.Error($"Function SendDetailsAsync failed: {ex.Message}");
                return false;
            }
            finally { Console.WriteLine("Done a Testing"); linkedCts?.Dispose(); timeoutCts?.Dispose(); }
        }

    }
}
