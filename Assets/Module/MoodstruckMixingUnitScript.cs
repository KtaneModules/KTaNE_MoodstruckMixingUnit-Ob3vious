using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MoodstruckMixingUnitScript : MonoBehaviour
{
    public static string[] Emotions = { "hollow", "disturbed", "angry", "distressed", "uneasy", "provoked", "frightened", "confused", "defensive", "neutral", "determined", "aggressive", "impatient", "invigorated", "vibrant", "nervous", "anticipating", "agitated", "happy", "confident", "empowered", "enthusiastic", "excited", "brave", "enamored", "lustful", "overwhelmed" };

    private List<int> _goodEmotions;
    private List<int> _badEmotions;
    private List<int> _solutions;

    private int[] _sensitivities;
    private int _minimumCost;

    public TextMesh Text;
    public MeshRenderer[] Liquids;
    public Transform[] Valves;
    public KMSelectable Submit;

    private float[] _values;
    private bool[] _isHeld;

    private bool _isSolved;

    private int _moduleId = 0;
    private static int _moduleIdCounter = 1;

    void Start()
    {
        _isSolved = false;
        _moduleId = _moduleIdCounter++;

        _values = new float[3];
        _isHeld = new bool[3];

        for (int i = 0; i < Valves.Length; i++)
        {
            Liquids[i].material.color = new Color[] { new Color32(0xcc, 0xee, 0xff, 0x60), new Color32(0xff, 0xcc, 0xee, 0x60), new Color32(0xee, 0xee, 0xee, 0x60) }[i];
            SetTube(i, 0);
            int i2 = i;
            KMSelectable selectable = Valves[i].GetComponentInChildren<KMSelectable>();
            selectable.OnInteract += () =>
            {
                if (_isSolved)
                    return false;

                if (_values[i2] > 0)
                {
                    _isHeld[i2] = true;
                    StartCoroutine(PushTube(i2));
                }
                else
                {
                    _isHeld[i2] = true;
                    StartCoroutine(PullTube(i2));
                }
                return false;
            };
            selectable.OnInteractEnded += () =>
            {
                _isHeld[i2] = false;
            };
        }

        Submit.OnInteract += () =>
        {
            GetComponent<KMAudio>().PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, Submit.transform);
            Submit.AddInteractionPunch();

            if (_isSolved)
                return false;

            Log("Submitting the following concentrations: {0}.", _values.Select(x => x.ToString("0.000")).Join(", "));

            int result = CheckSolution(_values, _sensitivities, _solutions, _minimumCost);

            int septimal = GetSeptimalFromFloats(_values, _sensitivities);
            if (septimal == -1)
                Log("The experience you offered is: death.");
            else
            {
                List<int> experience = GetExperience(septimal);
                Log("The experience you offered is: {0}.", experience.Select(x => Emotions[x]).Join(", "));
                if (result >= 0)
                {
                    Log("The spent amount of substances is {0}.", (10 * CalculateCost(_values, _sensitivities) / (100f + _sensitivities[0]) / (100f + _sensitivities[1]) / (100f + _sensitivities[2])).ToString("0.000"));

                    Log(new string[] { "The selected amounts resulted in a valid solution, but use an excessive amount of hormones. Passing the module, but incurring a strike.", "The selected amounts resulted in a valid solution. Passing the module." }[result]);
                    _isSolved = true;
                    Text.text = new string[] { "Waste less next time", "Approved" }[result];
                    GetComponent<KMBombModule>().HandlePass();
                }
            }

            if (result <= 0)
            {
                if (result == -1)
                    Log("The selected amounts do not result in the best possible experience. Incurring a strike.");
                GetComponent<KMBombModule>().HandleStrike();
            }

            return false;
        };

        int quality = GeneratePuzzle();

        Log("The good emotions are: {0}. The bad emotions are: {1}.", _goodEmotions.Select(x => Emotions[x]).Join(", "), _badEmotions.Select(x => Emotions[x]).Join(", "));

        Log("Rule {0} applies.", 7 - quality);

        Log("The sensitivities are: {0}.", _sensitivities.Select(x => (x < 0 ? "-0." : "+0.") + Mathf.Abs(x).ToString("00")).Join(" "));

        Log("The minimal amount of substances needed is {0}.", (10 * _minimumCost / (100f + _sensitivities[0]) / (100f + _sensitivities[1]) / (100f + _sensitivities[2])).ToString("0.000"));

        Log("The possible ranges that are potentially non-wasteful are: {0}.", _solutions.Where(x => CalculateCost(x, _sensitivities) * 2 <= _minimumCost * 3).Select(x => "[" + IdentifyRange(x / 49, _sensitivities[0]) + ", " + IdentifyRange(x / 7 % 7, _sensitivities[1]) + ", " + IdentifyRange(x % 7, _sensitivities[2]) + "]").Join(", "));

        Text.text = _sensitivities.Select(x => (x < 0 ? "-0." : "+0.") + Mathf.Abs(x).ToString("00")).Join(" ") + "\r\n" + _goodEmotions.Select(x => Emotions[x]).Join(", ") + "\r\n" + _badEmotions.Select(x => Emotions[x]).Join(", ");
    }

    private void SetTube(int index, float value)
    {
        Liquids[index].transform.localScale = new Vector3(1, 1, value * 5);
        Valves[index].transform.localPosition = new Vector3(0, value / 20, 0);
    }

    private IEnumerator PullTube(int index)
    {
        while (_isHeld[index] && _values[index] < 1)
        {
            _values[index] += Time.deltaTime / 4;
            if (_values[index] > 1)
                _values[index] = 1;

            SetTube(index, _values[index]);

            yield return null;
        }
    }

    private IEnumerator PushTube(int index)
    {
        while (_isHeld[index] && _values[index] > 0)
        {
            _values[index] -= Time.deltaTime * 2;
            if (_values[index] < 0)
                _values[index] = 0;

            SetTube(index, _values[index]);

            yield return null;
        }
    }

    private int GeneratePuzzle()
    {
        Queue<int> emotions = new Queue<int>(Enumerable.Range(0, 27).ToList().Shuffle());
        int goodCount = UnityEngine.Random.Range(2, 4);
        int badCount = UnityEngine.Random.Range(3, 5);
        _goodEmotions = new List<int>();
        _badEmotions = new List<int>();
        while (goodCount-- > 0)
            _goodEmotions.Add(emotions.Dequeue());
        while (badCount-- > 0)
            _badEmotions.Add(emotions.Dequeue());

        _solutions = new List<int>();
        int quality = -1;
        for (int i = 0; i < 343; i++)
        {
            int newQuality = AssessExperienceQuality(i, _goodEmotions, _badEmotions);
            if (newQuality < quality)
                continue;
            if (newQuality > quality)
            {
                quality = newQuality;
                _solutions.Clear();
            }
            _solutions.Add(i);
        }

        _sensitivities = Enumerable.Range(0, 3).Select(x => UnityEngine.Random.Range(-25, 26)).ToArray();

        _minimumCost = -1;
        foreach (int solution in _solutions)
        {
            int newCost = CalculateCost(solution, _sensitivities);
            if (_minimumCost != -1 && newCost >= _minimumCost)
                continue;
            _minimumCost = newCost;
        }

        return quality;
    }

    private void Log(string text, params object[] args)
    {
        Debug.LogFormat("[Moodstruck Mixing Unit #{0}] {1}", _moduleId, string.Format(text, args));
    }

    private static int GetSeptimalFromFloats(float[] concentrations, int[] sensitivities)
    {
        int[] newConcentrations = Enumerable.Range(0, concentrations.Length).Select(x => (int)((concentrations[x] * (100 + sensitivities[x])) / 10)).ToArray();
        if (newConcentrations.Any(x => x >= 7))
            return -1;
        int septimal = 0;
        int index = newConcentrations.Length - 1;
        int mult = 1;
        while (index >= 0)
        {
            septimal += newConcentrations[index] * mult;
            mult *= 7;
            index--;
        }

        return septimal;
    }

    private static int CheckSolution(float[] concentrations, int[] sensitivities, List<int> solutions, int minCost)
    {
        int septimal = GetSeptimalFromFloats(concentrations, sensitivities);
        if (septimal < 0)
            return -1;

        if (!solutions.Contains(septimal))
            return -1;

        if (CalculateCost(concentrations, sensitivities) * 2 > minCost * 3)
            return 0;
        return 1;
    }

    private static List<int> GetExperience(int septimalConcentration)
    {
        List<int> experience = new List<int>();
        while (experience.Count < 3)
        {
            experience.Add(SeptimalToTernary(septimalConcentration));
            septimalConcentration = HalveSeptimalConcentration(septimalConcentration);
        }

        return experience;
    }

    private static int AssessExperienceQuality(int septimalConcentration, List<int> goodEmotions, List<int> badEmotions)
    {
        List<int> experience = GetExperience(septimalConcentration);

        //from lowest to highest: best-good-bad-worst
        int experienceData = 0;
        if (experience.Contains(goodEmotions.First()))
            experienceData |= 1;
        if (goodEmotions.Skip(1).Any(x => experience.Contains(x)))
            experienceData |= 2;
        if (badEmotions.Skip(1).Any(x => experience.Contains(x)))
            experienceData |= 4;
        if (experience.Contains(badEmotions.First()))
            experienceData |= 8;

        switch (experienceData)
        {
            case 1 | 2:
                return 6;
            case 1:
                return 5;
            case 1 | 2 | 4:
                return 4;
            case 1 | 4:
                return 3;
            case 2:
                return 2;
            case 1 | 2 | 8:
                return 1;
            case 0:
                return 0;
            default:
                return -1;
        }
    }

    private static int HalveSeptimalConcentration(int septimalConcentration)
    {
        int div = 1;
        int newConcentration = 0;
        while (div <= septimalConcentration)
        {
            newConcentration += septimalConcentration / div % 7 / 2 * div;
            div *= 7;
        }
        return newConcentration;
    }

    private static int SeptimalToTernary(int septimalConcentration)
    {
        int div = 1;
        int div2 = 1;
        int newConcentration = 0;
        while (div <= septimalConcentration)
        {
            newConcentration += new int[] { 0, 1, 1, 2, 2, 2, 2 }[septimalConcentration / div % 7] * div2;
            div *= 7;
            div2 *= 3;
        }
        return newConcentration;
    }

    private static int CalculateCost(int septimalConcentration, int[] sensitivities)
    {
        int div = 1;
        int index = sensitivities.Length - 1;
        int cost = 0;
        while (div <= septimalConcentration)
        {
            int newCost = septimalConcentration / div % 7;
            //multiplying by other denominators instead of dividing by its own
            for (int i = 0; i < sensitivities.Length; i++)
            {
                if (i == index)
                    continue;
                newCost *= 100 + sensitivities[i];
            }
            cost += newCost;
            div *= 7;
            index--;
        }
        return cost;
    }

    private static float CalculateCost(float[] concentrations, int[] sensitivities)
    {
        float cost = 0;
        for (int i = 0; i < concentrations.Length; i++)
        {
            //just trust me that this all works to match the integers
            float newCost = concentrations[i] / 10;
            //following a previously established convention to get similar values
            for (int j = 0; j < sensitivities.Length; j++)
                newCost *= 100 + sensitivities[j];
            cost += newCost;
        }
        return cost;
    }

    private static string IdentifyRange(int septimalDigit, int sensitivity)
    {
        return ((float)septimalDigit * 10 / (100 + sensitivity)).ToString("0.000") + "-" + ((float)(septimalDigit + 1) * 10 / (100 + sensitivity)).ToString("0.000");
    }



#pragma warning disable 414
    private string TwitchHelpMessage = "'!{0} set 2 0.41' to set syringe 2 to 0.41. Values must be given with 2 decimals accuracy and be between 0.00 and 1.00, both inclusive. '!{0} submit' to submit.";
#pragma warning restore 414
    IEnumerator ProcessTwitchCommand(string command)
    {
        yield return null;

        command = command.ToLowerInvariant();
        string[] commands = command.Split(' ');
        if (commands.Length == 3 && commands[0] == "set" && commands[1].Length == 1 && commands[2].Length == 4)
        {
            float value;

            if (!"123".Contains(commands[1][0]) || !float.TryParse(commands[2], out value) || value < 0 || value > 1)
            {
                yield return "sendtochaterror Invalid command.";
                yield break;
            }

            int pos = commands[1][0] - '1';

            if (_values[pos] > 0 && _values[pos] < value)
            {
                Valves[pos].GetComponentInChildren<KMSelectable>().OnInteract();
                yield return new WaitUntil(() => _values[pos] <= 0);
                Valves[pos].GetComponentInChildren<KMSelectable>().OnInteractEnded();
                yield return new WaitForSeconds(0.1f);
            }

            if (_values[pos] == value)
                yield break;

            bool above = _values[pos] > value;
            Valves[pos].GetComponentInChildren<KMSelectable>().OnInteract();
            yield return new WaitUntil(() => (above &&_values[pos] <= value) || (!above && _values[pos] >= value));
            Valves[pos].GetComponentInChildren<KMSelectable>().OnInteractEnded();
            //slight cheat to make it feel fair
            _values[pos] = value;
            SetTube(pos, value);
        }
        else if (commands.Length == 1 && commands[0] == "submit")
        {
            Submit.OnInteract();
        }
        else
        {
            yield return "sendtochaterror Invalid command.";
            yield break;
        }
    }

    IEnumerator TwitchHandleForcedSolve()
    {
        int bestSolution = -1;
        int minCost = -1;
        foreach (int solution in _solutions)
        {
            int newCost = CalculateCost(solution, _sensitivities);
            if (minCost != -1 && newCost >= minCost)
                continue;
            bestSolution = solution;
            minCost = newCost;
        }

        int div = 1;
        int index = _sensitivities.Length - 1;
        float[] amounts = new float[_sensitivities.Length];
        while (div <= bestSolution)
        {
            //adding minor error margin from lower bound
            amounts[index] = (bestSolution / div % 7) / (100f + _sensitivities[index]) * 10 * 1.001f;
            div *= 7;
            index--;
        }

        for (int i = 0; i < 3; i++)
        {
            if (_values[i] > 0 && _values[i] < amounts[i])
            {
                Valves[i].GetComponentInChildren<KMSelectable>().OnInteract();
                yield return new WaitUntil(() => _values[i] <= 0);
                Valves[i].GetComponentInChildren<KMSelectable>().OnInteractEnded();
                yield return new WaitForSeconds(0.1f);
            }

            if (_values[i] == amounts[i])
                continue;

            bool above = _values[i] > amounts[i];
            Valves[i].GetComponentInChildren<KMSelectable>().OnInteract();
            yield return new WaitUntil(() => (above && _values[i] <= amounts[i]) || (!above && _values[i] >= amounts[i]));
            Valves[i].GetComponentInChildren<KMSelectable>().OnInteractEnded();
            //slight cheat again
            _values[i] = amounts[i];
            SetTube(i, amounts[i]);

            yield return new WaitForSeconds(0.1f);
        }

        Submit.OnInteract();

        yield return null;
    }
}
