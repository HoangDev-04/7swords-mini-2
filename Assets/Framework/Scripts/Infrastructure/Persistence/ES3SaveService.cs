using System;
using Framework.Domain.Contracts;

namespace Framework.Infrastructure.Persistence
{
    /// <summary>Easy Save 3 backed ISaveService. Single save file in persistentDataPath.</summary>
    public sealed class ES3SaveService : ISaveService
    {
        private readonly ES3Settings _settings;

        public ES3SaveService(string fileName = "FrameworkSave.dat")
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("Save file name is required.", nameof(fileName));
            }

            _settings = new ES3Settings(fileName);
        }

        public void Save<T>(string key, T value) => ES3.Save(key, value, _settings);

        public T Load<T>(string key, T defaultValue) => ES3.Load(key, defaultValue, _settings);

        public bool Exists(string key) => ES3.KeyExists(key, _settings);

        public void Delete(string key) => ES3.DeleteKey(key, _settings);
    }
}
