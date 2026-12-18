namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>Score of successes in a row. A failure sends the streak back to zero. Nothing is saved.</summary>
    public class ComboCounter
    {
        /// <summary>Successes in a row right now.</summary>
        public int Count { get; private set; }

        /// <summary>Longest streak since the last <see cref="Reset"/>.</summary>
        public int Best { get; private set; }

        /// <summary>Adds a success and returns the new streak.</summary>
        public int RegisterSuccess()
        {
            Count++;
            if (Count > Best)
                Best = Count;
            return Count;
        }

        /// <summary>Breaks the streak; <see cref="Best"/> is kept.</summary>
        public void RegisterFailure() => Count = 0;

        /// <summary>Starts over (new round or game): streak and best back to zero.</summary>
        public void Reset()
        {
            Count = 0;
            Best = 0;
        }
    }
}
