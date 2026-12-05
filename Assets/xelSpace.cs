using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using rnd = UnityEngine.Random;
using KModkit;
using System.Linq;
using System.Text.RegularExpressions;

public class xelSpace : MonoBehaviour {
    public KMSelectable spaceBar;
    public KMModSettings modSettings;
    public MeshRenderer background;
    public TextMesh displayMesh;
    public Material[] spaceMats;
    int spaceIndex;
    string[] allQuotes = new string[] {"Thats one small step for man one giant leap for mankind ",
    "Space is big Really big You just wont believe how vastly hugely mind bogglingly big it is I mean you may think its a long way down the road to the chemist but thats just peanuts to space ",
    "Who are we We find that we live on an insignificant planet of a humdrum star lost in a galaxy tucked away in some forgotten corner of a universe in which there are far more galaxies than people ",
    "These are the voyages of the Starship Enterprise Its five year mission to explore strange new worlds to seek out new life and new civilizations to boldly go where no man has gone before ",
    "Space It seems to go on and on forever Then you get to the end and a monkey starts throwing barrels at you ",
    "Houston we have a problem ",
    "If you want to have a program for moving out into the universe you have to think in centuries not in decades ",
    "The nitrogen in our DNA the calcium in our teeth the iron in our blood the carbon in our apple pies were made in the interiors of collapsing stars We are made of starstuff ",
    "Since in the long run every planetary society will be endangered by impacts from space every surviving civilization is obliged to become spacefaring ",
    "Every one of us is in the cosmic perspective precious If a human disagrees with you let him live In a hundred billion galaxies you will not find another ",
    "If you wish to make an apple pie from scratch you must first invent the universe ",
    "A long time ago in a galaxy far far away ",
    "There are those who believe that life here began out there far across the universe with tribes of humans who may have been the forefathers of the Egyptians or the Toltecs or the Mayans ",
    "It was the dawn of the third age of mankind ten years after the Earth Minbari war The Babylon Project was a dream given form ",
    "And the word went forth to every outpost of humanity and they came the Aries the Gemons the Virgos the Scorpios the Pisceans and the Sagitarrans "};
    string usedQuote;
    bool inputting, pressedSpace;
    public KMBombInfo bomb;
    public KMBombModule module;
    public KMAudio sound;
    int moduleId;
    static int moduleIdCounter = 1;
    int currentChar = 0;
    bool solved, countCharacters = true;
    static List<int>[] storedExpectedSpacePresses;
    List<int> usedQuoteExpectedSpacePresses;

    // Twitch Plays stuff
    private IDictionary<string, object> tpAPI;
    private bool tpActive = false;
    private bool coroutineRunning = false;
    private Queue<int> pressTimes = new Queue<int>();
    private bool ZenModeActive;
    
    IEnumerator SpaceHandler;

    XelSpaceSettings spaceSettings = new XelSpaceSettings();

    static List<int>[] GetSpacesInQuotes(params string[] quotes)
    {
        return quotes.Select(a => Enumerable.Range(0, a.Length).Where(b => a[b] == ' ').ToList()).ToArray();
    }
    string QuickFormatTime(int secondsTimeStamp)
    {
        return string.Format("{0}:{1}", secondsTimeStamp / 60, (secondsTimeStamp % 60).ToString("00"));
    }

    void Awake()
    {
        moduleId = moduleIdCounter++;
        try
        {
            var obtainedSettings = new ModConfig<XelSpaceSettings>("XelSpaceSettings");
            spaceSettings = obtainedSettings.Settings;
            obtainedSettings.Settings = spaceSettings;
            countCharacters = spaceSettings.DisplayProgressPartially;
        }
        catch
        {
            Debug.LogWarningFormat("<Space Settings> Settings do not work as intended! Using default settings!");
            countCharacters = false;
        }
        storedExpectedSpacePresses = GetSpacesInQuotes(quotes: allQuotes);
        spaceBar.OnInteract += delegate { PressSpace(); return false; };
    }

    void Start()
    {
        spaceIndex = rnd.Range(0, 15);
        background.material = spaceMats[spaceIndex];
        usedQuote = allQuotes[spaceIndex];
        usedQuoteExpectedSpacePresses = storedExpectedSpacePresses[spaceIndex];
        Debug.LogFormat("[Space #{0}] The quote, without punctuation is \"{1}\".", moduleId, allQuotes[spaceIndex]);
        Debug.LogFormat("[Space #{0}] Press the space bar to begin. Then press the space bar when the Xth characters are spaces: {1}", moduleId, usedQuoteExpectedSpacePresses.Select(a => a + 1).Join(", "));
        GameObject tpAPIGameObject = GameObject.Find("TwitchPlays_Info");
        if (tpAPIGameObject != null)
        {
            tpAPI = tpAPIGameObject.GetComponent<IDictionary<string, object>>();
        }
        StartCoroutine(ProcessQueue());
    }

    void PressSpace()
    {
        spaceBar.AddInteractionPunch();
        sound.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, spaceBar.transform);
        if (!solved)
        {
            if (!inputting)
            {
                currentChar = 0;
                displayMesh.text = countCharacters ? (currentChar + 1).ToString() : "";
                displayMesh.color = Color.white;
                SpaceHandler = HandleSpaceCoroutine();
                StartCoroutine(SpaceHandler);
                inputting = true;
                Debug.LogFormat("[Space #{0}] Module activated at {1}.", moduleId, bomb.GetFormattedTime());
                var secondsLeftFloored = Mathf.FloorToInt(bomb.GetTime());
                if (!ZenModeActive && secondsLeftFloored < usedQuoteExpectedSpacePresses.Last())
                {
                    Debug.LogFormat("[Space #{0}] Well this is awkward. You don't have enough timer ticks left to go through the entire phrase.", moduleId);
                    Debug.LogFormat("[Space #{0}] At best, you can get these time stamps: {1}", moduleId, usedQuoteExpectedSpacePresses.Where(a => a < secondsLeftFloored).Select(a => QuickFormatTime(secondsLeftFloored - a)).Join(", "));
                }
                else
                    Debug.LogFormat("[Space #{0}] Expected time stamps for each space bar press: {1}", moduleId,
                        usedQuoteExpectedSpacePresses.Select(a => QuickFormatTime(secondsLeftFloored + (ZenModeActive ? 1 : -1) * a)).Join(", "));
            }
            else
            {
                pressedSpace = true;
            }
        }
    }

    IEnumerator HandleSpaceCoroutine()
    {
        //float storedActivationTime = (int)bomb.GetTime();
        while (currentChar < usedQuote.Length)
        {
            int storedTime = (int)bomb.GetTime();
            while (storedTime == (int)bomb.GetTime())
                yield return null;
            float progress = (float)currentChar / usedQuote.Length;

            if (countCharacters)
            {
                displayMesh.color = new Color(1, 1, 1, 1f - (progress * 4f));
                displayMesh.text = progress >= 0.25f ? "" : (currentChar + 1).ToString();
            }
            if (usedQuoteExpectedSpacePresses.Contains(currentChar) ^ pressedSpace)
            {
                pressTimes.Clear();
                if (!pressedSpace)
                    Debug.LogFormat("[Space #{0}] Character #{1} was a space, but the space bar was not pressed when the timer rolled to {2}. Strike!", moduleId, currentChar + 1, bomb.GetFormattedTime());
                else
                    Debug.LogFormat("[Space #{0}] Character #{1} was not a space, but the space bar was pressed when the timer rolled to {2}. Strike!", moduleId, currentChar + 1, bomb.GetFormattedTime());
                module.HandleStrike();
                StopCoroutine(SpaceHandler);
                inputting = false;
                pressedSpace = false;
                StopAllCoroutines();
                displayMesh.color = Color.red;
                displayMesh.text = (currentChar + 1).ToString();
                StartCoroutine(ProcessQueue()); // Restart queue coroutine
                yield break;
            }

            currentChar++;
            pressedSpace = false;
        }
        displayMesh.color = Color.green;
        displayMesh.text = "DONE";
        module.HandlePass();
        solved = true;
        sound.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.CorrectChime, transform);
        Debug.LogFormat("[Space #{0}] Module solved.", moduleId);
    }

    // Twitch Plays handling by BCMGF1137/19#5398

    private string TwitchHelpMessage = "\"!{0} 100:05 6001 99:59 5994\" [Queue a series of presses at specific times (no limit to how many). The module will NOT stay selected when a press is happening. The queue will clear itself when the module strikes.]"
        + "\n\"!{0} list\" // \"!{0} listqueue\" // \"!{0} list queue\" [List out all queued times.]"
        + "\n\"!{0} clear\" // \"!{0} clearqueue\" // \"!{0} clear queue\" [Clear the queue of times. DO NOT USE THIS unless you know what you are doing.]";

    public IEnumerator ProcessTwitchCommand(string command)
    {
        tpActive = true; // TP is *certainly* active

        // Is this a valid command to clear the queue?
        if ("clear,clearqueue,clear queue".Split(',').Contains(command.ToLowerInvariant()))
        {
            yield return null;
            pressTimes.Clear();
            yield return "sendtochat The queue has been cleared!";
            yield break;
        }
        if ("list,listqueue,list queue".Split(',').Contains(command.ToLowerInvariant()))
        {
            yield return null;
            if (pressTimes.Count() > 0) yield return "sendtochat " + pressTimes.Select(x => intToTime(x)).Join(", ");
            else yield return "sendtochat The queue is currently empty!";
            yield break;
        }

        string[] parameters = command.Split(' '); // Split the command by spaces
        int[] inputTypes = new int[parameters.Length]; // What types of inputs do we have? 0=invalid, 1=number, 2=formattedtime

        for (int i = 0; i < parameters.Length; i++)
        {
            Match match = Regex.Match(parameters[i], "^\\d+:\\d\\d$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            if (match.Success)
            {
                inputTypes[i] = 2; // Formatted Time (#:##, ##:##, ###:##, etc.)
            }
            else
            {
                match = Regex.Match(parameters[i], "^\\d+$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    inputTypes[i] = 1; // Number (#, ##, ###, ####, etc.)
                }
                else
                {
                    inputTypes[i] = 0; // Invalid Input, break the loop
                    break;
                }
            }
        }

        if (inputTypes.Any(x => x == 0)) // Prevent the command from being sent if invalid
        {
            yield return "sendtochaterror That command doesn't exist! The first invalid (time) parameter was \""
                + parameters[Array.IndexOf(inputTypes, 0)] + "\".";
        }
        else // Valid command, interpret all times
        {
            yield return null;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (inputTypes[i] == 1) // Input is a number
                {
                    int aNum;
                    if (!int.TryParse(parameters[i], out aNum))
                    {
                        yield return string.Format("sendtochaterror The given time stamp \"{0}\" contains a value that cannot be converted!", parameters[i]);
                        yield break;
                    }
                    pressTimes.Enqueue(aNum);
                }
                else // Input is in formatted time (MM:SS)
                {
                    int[] nums = new int[2];
                    var possibleVals = parameters[i].Split(':');
                    for (var x = 0; x < 2; x++)
                    {
                        int allowedVal;
                        if (!int.TryParse(possibleVals[x], out allowedVal))
                            {
                                yield return string.Format("sendtochaterror The given time stamp \"{0}\" contains a value that cannot be converted!", parameters[i]);
                                yield break;
                            }
                        nums[x] = allowedVal;
                    }

                    int convertedTime = nums[0] * 60 + nums[1];
                    pressTimes.Enqueue(convertedTime);
                }
            }

            yield return "solve";
            yield return "strike";
            yield return "sendtochat The first space bar press will be at " + intToTime(pressTimes.Peek()) + "!\n"
                + parameters.Length + " press(es) have been queued!";
        }
    }

    private string intToTime(int x) // Converts an integer x into the format ##:##.
    {
        string result = "" + (x / 60) + ":"; // Number of minutes (seconds divided by 60)
        result += ("" + (x % 60)).PadLeft(2, '0'); // Number of seconds (seconds modulo 60)
        return result;
    }

    private IEnumerator ProcessQueue()
    {
        while (!solved)
        {
            if (tpActive)
            {
                if (pressTimes.Count() != 0)
                {
                    if (Mathf.Floor(bomb.GetTime()) == pressTimes.Peek())
                    {
                        spaceBar.OnInteract();
                        pressTimes.Dequeue();
                        if (pressTimes.Count() == 0)
                        {
                            if (tpAPI != null) tpAPI["ircConnectionSendMessage"] = "The space bar has been pressed. There is no next press!";
                            Debug.LogFormat("[Space #{0}] Twitch Plays: Pressed the space bar at {1}. There is no next press!", moduleId, bomb.GetFormattedTime());
                        }
                        else
                        {
                            if (tpAPI != null) tpAPI["ircConnectionSendMessage"] = "The space bar has been pressed. The next press is at " + intToTime(pressTimes.Peek()) + "!";
                            Debug.LogFormat("[Space #{0}] Twitch Plays: Pressed the space bar at {1}. The next press is at " + intToTime(pressTimes.Peek()) + "!", moduleId, bomb.GetFormattedTime());
                        }
                    }
                }
            }
            yield return null;
        }
    }
    // Autosolver Handler by VFlyer
    void TwitchHandleForcedSolve()
    {
        StartCoroutine(SpaceAutosolveCoroutine());
    }

    IEnumerator SpaceAutosolveCoroutine()
    {
        if (!inputting)
            spaceBar.OnInteract();
        var idxSpaces = Enumerable.Range(0, usedQuote.Length).Where(a => usedQuote[a] == ' ');
        Debug.LogFormat("<Space #{0}> Spaces in the following indices of the quote: {1}", moduleId, idxSpaces.Join());
        while (!solved)
        {
            while (!idxSpaces.Contains(currentChar))
            {
                if (solved) yield break;
                yield return null;
            }
            if (!pressedSpace)
            {
                spaceBar.OnInteract();
                while (idxSpaces.Contains(currentChar))
                    yield return null;
            }
        }
    }
}
