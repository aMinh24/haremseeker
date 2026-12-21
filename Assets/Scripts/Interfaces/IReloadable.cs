using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IReloadable<T>
{
        /// <summary>
        /// Event triggered right after all data types're reloaded
        /// </summary>
        public event Action<List<T>> OnDataReloaded;
        
        /// <summary>
        /// Reload data by types
        /// </summary>
        public Task ReloadData(List<T> dataTypes);

        /// <summary>
        /// Auto reload after a delay
        /// </summary>
        /// <returns></returns>
        public IEnumerator AutoReload();
}