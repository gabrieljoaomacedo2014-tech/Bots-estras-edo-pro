WindBot + Ollama v0.3 experimental - Feelin' Lucky - Toon
Base: WindBot-Ollama-PC-v02 (ProjectIgnis WindBot 20260711)

Main deck: 20; Extra deck: 4; unchanged from Toon_Feelin_Lucky_v1.ydk.
New bot: Feelin' Lucky - Toon (engine ToonLucky, deck file AI_ToonLucky.ydk).
Original Lucky and other decks retained. Use local duel with custom deck size
or disabled deck checking, allowing OCG cards. Ollama qwen2.5:7b must be running.
Build: dotnet build WindBot.csproj -c Release -p:TargetFrameworkVersion=v4.8
Deploy all contents of bin\Release as a separate WindBot folder after backing up
existing installation. Do not merge mismatched executors/libraries.
Log: %LOCALAPPDATA%\WindBot-Toon\decisions.log
START = bot instantiated; AI = valid model choice; RULE = deterministic choice;
FALLBACK = request failed or invalid output. No training performed.
Main phase, optional chains, optional effects, single-card selections use bounded
legal candidates with heuristic fallback. Material selection, direct attacks and
other prompts use rules/engine defaults. Not all complex card-specific choices
are handled. This code was inspected but not compiled or duel-tested by author.
