using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hippocampus_Desktop_Pets.Scripts.Core
{
    public static class DirtyRegionHandler
    {
        public static Region toInvalidate = new Region();
        private static Semaphore invalidateSemaphore = new Semaphore(1, 1);

        public static void InvalidateRectangle(Rectangle rect)
        {
            invalidateSemaphore.WaitOne();
            toInvalidate.Union(rect);
            invalidateSemaphore.Release();
        }
    }
}
