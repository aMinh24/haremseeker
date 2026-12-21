using System.Collections;
using System.Collections.Generic;
using System.Drawing;

public enum ArrowDirection
{
    Top,
    Right,
    Bottom,
    Left
}

public class Tutorials
{
    public IEnumerable<Tutorial> tutorials;
}

public class Tutorial
{
    public int order;
    public string name;
    public IEnumerable<TutorialStep> steps;
}

public class TutorialStep
{
    public int order;
    public TutorialAction action;
    public Guidebox guideBox;
    public Hand hand;
    public Blink blink;
    public InfoModal infoModal;
    public string scene;
    public IEnumerable<TutorialDisabledObject> disabledObjects;
    public TutorialCondition condition;
    public bool checkPoint;
    public bool isFinish;
    public bool hasBackdrop;
    public bool backdropTransparent;
    public bool hasModal;
    public bool hasModalAnimation;
}

public class TutorialCondition
{
    public string name;
    public Dictionary<string, string> value;
}
public class TutorialAction
{
    public string name;
    public TutorialActionTarget target;
}

public class TutorialActionTarget
{
    public string name;
    public bool highlight;
}

public class TutorialDisabledObject{
    public string name;
    public string scene;
}

public class InfoModal
{
    public string header;
    public string text;
    public int backgroundIndex;

}

public class Guidebox
{
    public BoxPosition position;
    public int height;
    public int width;
    public ArrowDirection arrowDirection;
    public string text;
}

public class Hand
{
    public BoxPosition position;
    public BoxRotation rotation;
    public string text;

}
public class Blink
{
    public BoxPosition position;
    public TutorialActionTarget target;
    public float height;
    public float width;
    public bool isBuilding; 

}
public class BoxPosition
{
    public int x;
    public int y;
}

public class BoxRotation
{
    public float x;
    public float y;
    public float z;
}

public class TutorialProgress
{
    public int group;
    public int step;

    public TutorialProgress(int group, int step)
    {
        this.group = group;
        this.step = step;
    }
}