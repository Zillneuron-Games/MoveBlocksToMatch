using System.Runtime.CompilerServices;

// EditMode tests (Assets/Tests/Editor, compiled into Assembly-CSharp-Editor) use the internal test seams
// of the account services. Nothing is exposed to the player build.
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]
