using System.Collections.Generic;
using UnityEngine;

public enum MouseCursorType
{
	Arrow = 0,
	Hand = 1,
	Drag = 2
}
public class MouseMgr : MonoBehaviour
{
	private int mouseCursorIndex = -1;
	public List<Texture2D> cursors;

	public bool visible = true;
	public static MouseMgr Instance {get; private set;}

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
		else if (Instance != this)
		{
			Destroy(gameObject);
		}

		DontDestroyOnLoad(gameObject);
	}

	private void Start()
	{
		setCursor(0);
		Cursor.visible = visible;
	}

	public void setVisible(bool isVisible)
	{
		if (SystemInfo.deviceType == DeviceType.Desktop)
		{
			visible = isVisible;
			Cursor.visible = visible;
		}
		else
		{
			visible = false;
			Cursor.visible = false;
		}
	}

	public void setCursor(MouseCursorType cursor)
	{
		setCursor((int)cursor);
	}

	public void setCursor(int index)
	{
		if (mouseCursorIndex == index) return;
		Cursor.SetCursor(cursors[index], Vector3.zero, CursorMode.ForceSoftware);
		mouseCursorIndex = index;
	}
	
	public static void SetCursor(MouseCursorType cursor)
	{
		SetCursor((int)cursor);
	}
	public static void SetCursor(int index)
	{
		Instance.setCursor(index);
	}

	public static void SetVisible(bool isVisible)
	{
		Instance.setVisible(isVisible);
	}

	public static bool Visibility => Instance.visible;
}
