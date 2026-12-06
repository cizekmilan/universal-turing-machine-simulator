using System;
using System.Collections.Generic;

namespace UTMS.Core
{
    /// <summary>
    /// Jedna přechodová funkce programu Turingova stroje.
    /// </summary>
    public class TransitionFunction
    {
        /// <summary>
        /// Název počátečního stavu podle nastavení.
        /// </summary>
        public static string InitialStateName { get; private set; }

        /// <summary>
        /// Název koncového stavu podle nastavení.
        /// </summary>
        public static string FinalStateName { get; private set; }

        static TransitionFunction()
        {
            InitialStateName = Properties.Settings.Default.InitialState;
            FinalStateName = Properties.Settings.Default.EndState;
        }

        /// <summary>
        /// Vytvoří výchozí přechodovou funkci.
        /// </summary>
        public TransitionFunction()
            : this(InitialStateName, '0', InitialStateName, '0', '0')
        {
        }

        /// <summary>
        /// Vytvoří přechodovou funkci z plné pětice hodnot.
        /// </summary>
        public TransitionFunction(string inputState, char inputSymbol, string outputState, char outputSymbol, char headMove)
        {
            InputState = inputState;
            InputSymbol = inputSymbol;
            OutputState = outputState;
            OutputSymbol = outputSymbol;
            HeadMove = headMove;
        }

        /// <summary>
        /// Stav, ve kterém se přechod uplatní.
        /// </summary>
        public string InputState { get; set; }

        /// <summary>
        /// Symbol, který musí být pod hlavou.
        /// </summary>
        public char InputSymbol { get; set; }

        /// <summary>
        /// Stav stroje po provedení přechodu.
        /// </summary>
        public string OutputState { get; set; }

        /// <summary>
        /// Symbol zapsaný na pásku.
        /// </summary>
        public char OutputSymbol { get; set; }

        /// <summary>
        /// Směr pohybu hlavy po provedení přechodu.
        /// </summary>
        public char HeadMove { get; set; }

        /// <summary>
        /// Určuje, zda přechod odpovídá zadanému stavu a symbolu.
        /// </summary>
        public bool Matches(string inputState, char inputSymbol)
        {
            return inputState == InputState && inputSymbol == InputSymbol;
        }
    }

    /// <summary>
    /// Runtime program Turingova stroje tvořený pouze seznamem přechodových funkcí.
    /// </summary>
    public class TuringMachineProgram
    {
        private readonly List<TransitionFunction> transitions;
        private readonly Dictionary<TransitionLookupKey, int> transitionIndexByKey;

        /// <summary>
        /// Vytvoří prázdný program.
        /// </summary>
        public TuringMachineProgram()
        {
            transitions = new List<TransitionFunction>();
            transitionIndexByKey = new Dictionary<TransitionLookupKey, int>();
        }

        /// <summary>
        /// Vytvoří program z formální definice stroje.
        /// </summary>
        public TuringMachineProgram(TuringMachineDefinition definition)
            : this()
        {
            LoadDefinition(definition);
        }

        /// <summary>
        /// Nastane po vložení nové přechodové funkce.
        /// </summary>
        public event TransitionLoadedHandler TransitionLoaded;

        /// <summary>
        /// Načtené přechodové funkce v pořadí programu.
        /// </summary>
        public IReadOnlyList<TransitionFunction> Transitions
        {
            get { return transitions; }
        }

        /// <summary>
        /// Nahradí přechody programu předanou definicí stroje.
        /// </summary>
        public void LoadDefinition(TuringMachineDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            transitions.Clear();
            transitionIndexByKey.Clear();
            foreach (TransitionFunction transition in definition.Transitions)
                AddTransition(transition.InputState, transition.InputSymbol, transition.OutputState, transition.OutputSymbol, transition.HeadMove);
        }

        /// <summary>
        /// Přidá přechodovou funkci do programu.
        /// </summary>
        public void AddTransition(string inputState, char inputSymbol, string outputState, char outputSymbol, char headMove)
        {
            int transitionIndex = transitions.Count;
            transitions.Add(new TransitionFunction(inputState, inputSymbol, outputState, outputSymbol, headMove));

            TransitionLookupKey key = new TransitionLookupKey(inputState, inputSymbol);
            if (!transitionIndexByKey.ContainsKey(key))
                transitionIndexByKey.Add(key, transitionIndex);

            TransitionLoaded?.Invoke(inputState, inputSymbol, outputState, outputSymbol, headMove);
        }

        /// <summary>
        /// Vyhledá první přechod odpovídající aktuálnímu stavu a symbolu pomocí interního indexu.
        /// </summary>
        public bool TryFindTransition(string inputState, char inputSymbol, out string outputState, out char outputSymbol, out char headMove, out int index)
        {
            outputState = "?";
            outputSymbol = '0';
            headMove = '0';
            index = -1;

            int foundIndex;
            if (!transitionIndexByKey.TryGetValue(new TransitionLookupKey(inputState, inputSymbol), out foundIndex))
                return false;

            index = foundIndex;
            TransitionFunction transition = transitions[index];
            outputState = transition.OutputState;
            outputSymbol = transition.OutputSymbol;
            headMove = transition.HeadMove;
            return true;
        }

        /// <summary>
        /// Klíč pro rychlé vyhledání přechodu podle aktuálního stavu a čteného symbolu.
        /// </summary>
        private struct TransitionLookupKey : IEquatable<TransitionLookupKey>
        {
            private readonly string inputState;
            private readonly char inputSymbol;

            public TransitionLookupKey(string inputState, char inputSymbol)
            {
                this.inputState = inputState;
                this.inputSymbol = inputSymbol;
            }

            public bool Equals(TransitionLookupKey other)
            {
                return inputState == other.inputState && inputSymbol == other.inputSymbol;
            }

            public override bool Equals(object obj)
            {
                if (!(obj is TransitionLookupKey))
                    return false;

                return Equals((TransitionLookupKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = inputState == null ? 0 : inputState.GetHashCode();
                    return (hash * 397) ^ inputSymbol.GetHashCode();
                }
            }
        }
    }
}
