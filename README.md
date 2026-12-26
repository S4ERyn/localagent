# LocalAgent
## Qwen 2.5 3B -- 
Coqui server runs in parallel with acceleration on WSL with custom vocoder to WAV => Wmplayer.exe

## Local configuration

Copy `local.config.example` to `local.config` at the solution root and fill in
your device URLs, weather coordinates, and speech settings. The two Ollama and
tool API base URLs should end in `/`. The file is JSON despite its extension.
Both apps load it from the source checkout. For separate deployments, place a
copy in each app's content root or set `LOCAL_AGENT_CONFIG` to the absolute path
of a shared file. Build and publish do not copy the private file.

LocalAgent also requires `prompt.local.json` in its content root. Give it the
shape `{"Assistant":{"SystemPrompt":"Your assistant instructions"}}`. Include
`{LocalPronunciation}` where you want the optional pronunciation rule inserted.
This file is not copied to build or publish output.

Commit the example, not `local.config`, `prompt.local.json`, `data\`, or
`audio\`. The example uses placeholder devices and weather coordinates and
binds HomeAgent to loopback.

## Notes on execution
Manually start HomeAgent.Api on target computer, set IPs as needed for devices

## Saved memories

LocalAgent stores saved memories, their timestamps, and their embeddings in
`data\memories.json` under the application's content root. The file is created
on the first save and loaded at startup. Conversation history stays in memory
and is cleared when the process restarts.

The file contains plain-text personal data. Keep it private and back it up if
you want to retain your memories. Run only one LocalAgent process per memory
file. If the file is invalid, startup fails rather than overwriting it.
