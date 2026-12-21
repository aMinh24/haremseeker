using System.Collections.Generic;
using UnityEngine;

public class AdvListView : MonoBehaviour
{
	public GameObject item;
	public GameObject slideHandle;
	public GameObject container;

	private List<GameObject> items;
	public Vector2 itemSize = Vector2.zero, scrollBarSize, listSize, containerSize;

	private int totalColumn, totalRow;

	private void Start()
	{
		init();
	}

	private void init()
	{
		if (itemSize != Vector2.zero) return;

		BoxCollider2D itemBC2D = item.GetComponent<BoxCollider2D>();
		if (itemBC2D == null)
		{
			item.AddComponent<BoxCollider2D>();
			itemBC2D = item.GetComponent<BoxCollider2D>();
		}
		itemSize = itemBC2D.bounds.size;

		slideHandle.AddComponent<AdvListSlideHandle>();
		var advSlideHandle = slideHandle.GetComponent<AdvListSlideHandle>();
		advSlideHandle.listView = this;
		itemBC2D = slideHandle.GetComponent<BoxCollider2D>();
		if (itemBC2D == null)
		{
			slideHandle.AddComponent<BoxCollider2D>();
			itemBC2D = slideHandle.GetComponent<BoxCollider2D>();
		}
		itemBC2D.isTrigger = false;
		itemBC2D.isTrigger = true;
		scrollBarSize = itemBC2D.bounds.size;

		itemBC2D = GetComponent<BoxCollider2D>();
		listSize = itemBC2D.bounds.size;
		Destroy(itemBC2D);
	}

	public void generateItems(int total)
	{
		init();

		items = new List<GameObject>();
		for (int i = 0; i < total; i++)
		{
			var temp = Common.duplicateObject(item);
			// if (item.transform.parent == container.transform)
			// {
			// 	temp.transform.SetParent(transform);
			// 	temp.transform.localScale = item.transform.localScale;
			// }

			temp.transform.SetParent(container.transform);
			items.Add(temp);
		}

		item.SetActive(false);

		reArrangeItems();
	}

	public void reArrangeItems()
	{
		init();

		var spacing = new Vector3(0.1f, 0.1f);
		totalColumn = 1;

		for (int i = 0; i < items.Count; i++)
		{
			totalColumn = i + 1;
			if ((i + 1) * (itemSize.x + spacing.x) + spacing.x >= listSize.x)
			{
				totalColumn = i;
				break;
			}
		}

		print("TOTAL COLUMN: " + totalColumn);
		print("ITEM SIZE: " + itemSize);

		var startPoint = transform.position + new Vector3(-listSize.x / 2, listSize.y / 2)
		+ new Vector3(itemSize.x / 2, -itemSize.y / 2) + new Vector3(spacing.x, -spacing.y);

		totalRow = (int)(items.Count / totalColumn);
		if (totalRow * totalColumn < items.Count) totalRow++;
		print("TOTAL ROW: " + totalRow);

		var currentPoint = startPoint;
		for (int i = 0; i < items.Count; i++)
		{
			items[i].transform.position = currentPoint;
			if ((i + 1) % totalColumn == 0)
			{
				currentPoint.x = startPoint.x;
				currentPoint.y -= itemSize.y + spacing.y;
			}
			else
			{
				currentPoint.x += itemSize.x + spacing.x;
			}
		}

		containerSize = new Vector3((totalColumn * (itemSize.x + spacing.x)) + spacing.x, (totalRow * (itemSize.y + spacing.y)) + spacing.y);

		print("CONTAINTER SIZE: " + containerSize);
	}

	public void scrollTo(float percent)
	{

		var distance = containerSize.y - listSize.y;

		if (distance <= 0) return;

		if (distance < 1) distance = distance * 0.3f;
		else if (distance < 3) distance = distance * 0.15f;
		else distance = distance * 0.14f;
		// distance -= totalRow * 0.05f;
		distance = distance * percent;

		if (distance < 0) distance = 0;

		container.transform.localPosition = new Vector3(0, distance);
	}
}
public class AdvListSlideHandle : MonoBehaviour
{
	private AdvListView _listView;
	public AdvListView listView
	{
		get { return _listView; }
		set
		{
			_listView = value;

		}
	}

	private bool isDragged = false;
	private Vector3 mouseDragStartPosition;
	private Vector3 spriteDragStartPosition;
	private float topY = 0, bottomY = 0;


	private void Start()
	{
		topY = transform.localPosition.y;
		bottomY = transform.localPosition.y - _listView.listSize.y + _listView.scrollBarSize.y;
	}

	private void OnMouseDown()
	{
		isDragged = true;
		mouseDragStartPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
		spriteDragStartPosition = transform.localPosition;
	}

	private void OnMouseDrag()
	{
		var newPosition = spriteDragStartPosition + (mousePosition() - mouseDragStartPosition);
		if (newPosition.y > topY) newPosition.y = topY;
		else if (newPosition.y < bottomY) newPosition.y = bottomY;
		transform.localPosition = new Vector3(transform.localPosition.x, newPosition.y);

		var percent = Vector3.Distance(transform.localPosition, new Vector3(transform.localPosition.x, topY)) / (_listView.listSize.y - _listView.scrollBarSize.y);
		_listView.scrollTo(percent);
	}

	private void OnMouseUp()
	{

	}

	private Vector3 mousePosition()
	{
		var mp = Camera.main.ScreenToWorldPoint(Input.mousePosition);
		return new Vector3(mp.x, mp.y);
	}
}
