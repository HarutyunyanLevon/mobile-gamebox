using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Gamebox.Core
{
    public static class Background
    {
        // For a task that nobody waits for: its error must show here.
        public static async void Run(Task task)
        {
            try { await task; }
            catch (OperationCanceledException) { } // the scene was closed
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
