namespace Framework.Domain.Contracts
{
    /// <summary>Save/load service contract. Implementation is storage-agnostic (Easy Save 3 by default).</summary>
    public interface ISaveService
    {
        void Save<T>(string key, T value);

        T Load<T>(string key, T defaultValue);

        bool Exists(string key);

        void Delete(string key);
    }
}
