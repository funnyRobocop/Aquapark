namespace NonameGame
{
    /// <summary>
    /// Источник ввода для бота. PlayerController использует его вместо GetInput,
    /// чтобы несколько ботов могли иметь независимый ввод без отдельных PlayerRef.
    /// </summary>
    public interface IBotInputSource
    {
        bool TryGetInput(float deltaTime, out NetworkInputData input);
    }
}