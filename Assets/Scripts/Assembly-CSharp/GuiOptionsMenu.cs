using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[AddComponentMenu("GUI/Menu/GuiOptionsMenu")]
public class GuiOptionsMenu : MonoBehaviour
{
	public delegate void OptionsHideDelegate();

	private enum E_Category
	{
		Display = 0,
		Controls = 1,
		Gameplay = 2,
		Sound = 3
	}

	private delegate bool RowCondition();

	private class Row
	{
		public E_Category Category;

		public GUIBase_Layout Layout;

		public GUIBase_Widget[] Widgets;

		public RowCondition Condition;
	}

	private static readonly string[] s_CategoryNames = new string[4] { "DISPLAY", "CONTROLS", "GAMEPLAY", "SOUND" };

	private const float TabY = 385f;

	private const float TabSpacing = 335f;

	private const float TabWidth = 290f;

	private const float TabHeight = 74f;

	private const float TabScale = 1.1f;

	private const float FirstRowY = 520f;

	private const float RowStep = 110f;

	public static GuiOptionsMenu Instance;

	private bool m_IsInitialized;

	private bool m_IsBuilding;

	private bool m_ShowPending;

	private E_Category m_CurrentCategory = E_Category.Display;

	private static string s_PivotOptName = "MainOpt";

	private static string s_LayoutOptSoundsName = "00Sounds_Layout";

	private static string s_LayoutOptControlsName = "00Controls_Layout";

	private static string s_LayoutOptButtonsName = "01Buttons_Layout";

	private static string s_ButtonOptPrevButtonName = "Prev_Button";

	private static string s_ButtonOptNextButtonName = "Next_Button";

	private static string s_ButtonOptResetButtonName = "Reset_Button";

	private static string s_SliderMusicName = "Music_Slider";

	private static string s_SliderSfxName = "Sfx_Slider";

	private static string s_SliderSensitivityName = "Sensitivity_Slider";

	private static string s_SwitchInvertYName = "InvertY_Switch";

	private static string s_SwitchLefthandedName = "Lefthanded_Switch";

	private static string s_ControlsSchemeName = "ControlScheme_Enum";

	private static string s_CustomiseButtonName = "CustomiseButton";

	private static string s_GamepadButtonName = "GamepadButton";

	private static string s_ButtonBackName = "Back_Button";

	private static string s_ResolutionEnumName = "Resolution_Enum";

	private static string s_FullscreenSwitchName = "Fullscreen_Switch";

	private static string s_VSyncSwitchName = "VSync_Switch";

	private static string s_AimAssistSwitchName = "AimAssist_Switch";

	private static string s_FovEnumName = "Fov_Enum";

	private GUIBase_Pivot m_PivotOpt;

	private GUIBase_Layout m_LayoutOptButtons;

	private GUIBase_Layout m_LayoutOptSounds;

	private GUIBase_Layout m_LayoutOptControls;

	private GUIBase_Switch m_SwitchYAxis;

	private GUIBase_Switch m_SwitchLefthanded;

	private GUIBase_Slider m_SliderMusic;

	private GUIBase_Slider m_SliderSfx;

	private GUIBase_Slider m_SliderSensitivity;

	private GUIBase_Button m_CustomiseButton;

	private GUIBase_Switch m_MusicOn_Switch;

	private GUIBase_Enum m_ControlSchemeEnum;

	private GUIBase_Enum m_GraphicEnum;

	private GUIBase_Button m_GpadButton;

	private GUIBase_Layout m_HelpLayout;

	private GUIBase_Button m_HelpButton;

	private GUIBase_Enum m_ResolutionEnum;

	private GUIBase_Label m_ResolutionValueLabel;

	private GUIBase_Switch m_FullscreenSwitch;

	private GUIBase_Switch m_VSyncSwitch;

	private GUIBase_Switch m_AimAssistSwitch;

	private GUIBase_Enum m_FovEnum;

	private GUIBase_Label m_FovValueLabel;

	private int m_FovIndex;

	private GUIBase_Button[] m_TabButtons = new GUIBase_Button[4];

	private List<Row> m_Rows = new List<Row>();

	private List<GUIBase_Widget> m_AlwaysHidden = new List<GUIBase_Widget>();

	private List<Vector2> m_Resolutions = new List<Vector2>();

	private int m_ResolutionIndex;

	public OptionsHideDelegate m_OnHideDelegate;

	private bool m_RunDelegateAfterPivotHide;

	public bool CustomiseEnabled { get; set; }

	public bool IsIngameMenu { get; set; }

	private void Awake()
	{
		Instance = this;
		m_IsInitialized = false;
		CustomiseEnabled = true;
	}

	private void Start()
	{
		GuiOptions.Load();
		if ((bool)GuiCustomizeControls.Instance)
		{
			GuiCustomizeControls.Instance.m_OnHideDelegate = OnCustomizeHide;
		}
	}

	private void LateUpdate()
	{
		if (!m_IsInitialized)
		{
			return;
		}
		if (m_RunDelegateAfterPivotHide && !m_PivotOpt.IsVisible())
		{
			m_RunDelegateAfterPivotHide = false;
			if (m_OnHideDelegate != null)
			{
				m_OnHideDelegate();
			}
		}
		else if (m_PivotOpt.IsVisible() && m_PivotOpt.IsControlEnabled() && Input.GetKeyDown(KeyCode.Escape))
		{
			OnTouchOptionsButtonBack(true);
		}
		else if (m_HelpLayout != null && m_HelpLayout.IsVisible() && Input.GetKeyDown(KeyCode.Escape))
		{
			OnBackFromHelp(true);
		}
		else if (m_PivotOpt.IsVisible() && m_PivotOpt.IsControlEnabled())
		{
			if (Input.GetKeyDown(KeyCode.Q))
			{
				SelectCategory((E_Category)(((int)m_CurrentCategory + 3) % 4));
			}
			else if (Input.GetKeyDown(KeyCode.E))
			{
				SelectCategory((E_Category)(((int)m_CurrentCategory + 1) % 4));
			}
		}
	}

	public void LateInitialize()
	{
		if (m_IsInitialized || m_IsBuilding)
		{
			return;
		}
		m_IsBuilding = true;
		StartCoroutine(BuildAndInitialize());
	}

	private IEnumerator BuildAndInitialize()
	{
		PrecacheObjects();
		while (!m_LayoutOptButtons.IsInitialized || !m_LayoutOptSounds.IsInitialized || !m_LayoutOptControls.IsInitialized)
		{
			yield return null;
		}
		List<KeyValuePair<GUIBase_Layout, GameObject>> clones = CreateRuntimeWidgets();
		yield return null;
		foreach (KeyValuePair<GUIBase_Layout, GameObject> clone in clones)
		{
			clone.Key.RegisterRuntimeWidgets(clone.Value);
		}
		RegisterDelegates();
		SetupTexts();
		ArrangeRows();
		ApplyOptionsToWidgets();
		ApplyGraphicsOptions();
		m_IsBuilding = false;
		m_IsInitialized = true;
		if (m_ShowPending)
		{
			m_ShowPending = false;
			Show();
		}
	}

	private void PrecacheObjects()
	{
		m_PivotOpt = MFGuiManager.Instance.GetPivot(s_PivotOptName);
		m_LayoutOptButtons = GuiBaseUtils.GetLayout(s_LayoutOptButtonsName, m_PivotOpt);
		m_LayoutOptSounds = GuiBaseUtils.GetLayout(s_LayoutOptSoundsName, m_PivotOpt);
		m_LayoutOptControls = GuiBaseUtils.GetLayout(s_LayoutOptControlsName, m_PivotOpt);
	}

	private static Transform FindDeep(Transform root, string name)
	{
		if (root.name == name)
		{
			return root;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform found = FindDeep(root.GetChild(i), name);
			if (found != null)
			{
				return found;
			}
		}
		return null;
	}

	private GameObject CloneWidget(GUIBase_Layout layout, string sourceName, string newName)
	{
		Transform source = FindDeep(layout.transform, sourceName);
		if (source == null)
		{
			Debug.LogError("GuiOptionsMenu: can't find '" + sourceName + "' in '" + layout.name + "'");
			return null;
		}
		GameObject clone = Object.Instantiate(source.gameObject, source.parent, false);
		clone.name = newName;
		return clone;
	}

	private List<KeyValuePair<GUIBase_Layout, GameObject>> CreateRuntimeWidgets()
	{
		List<KeyValuePair<GUIBase_Layout, GameObject>> clones = new List<KeyValuePair<GUIBase_Layout, GameObject>>();
		CreateTabs(clones);
		AddClone(clones, m_LayoutOptSounds, "Graphic_Label", "Resolution_Label");
		GameObject resolutionEnum = AddClone(clones, m_LayoutOptSounds, "GraphDetails_Enum", s_ResolutionEnumName);
		if (resolutionEnum != null)
		{
			PrepareResolutionEnum(resolutionEnum);
		}
		AddClone(clones, m_LayoutOptSounds, "MusicOn_Label", "Fullscreen_Label");
		AddClone(clones, m_LayoutOptSounds, "MusicOn_Switch", s_FullscreenSwitchName);
		AddClone(clones, m_LayoutOptSounds, "MusicOn_Label", "VSync_Label");
		AddClone(clones, m_LayoutOptSounds, "MusicOn_Switch", s_VSyncSwitchName);
		AddClone(clones, m_LayoutOptControls, "Control_Label", "Fov_Label");
		GameObject fovEnum = AddClone(clones, m_LayoutOptControls, s_ControlsSchemeName, s_FovEnumName);
		if (fovEnum != null)
		{
			m_FovIndex = GuiOptions.fieldOfView - GuiOptions.MinFieldOfView;
			m_FovValueLabel = PrepareValueEnum(fovEnum, GuiOptions.MaxFieldOfView - GuiOptions.MinFieldOfView + 1, m_FovIndex);
			Transform slider = FindDeep(m_LayoutOptControls.transform, s_SliderSensitivityName);
			if (slider != null)
			{
				CopyButtonArt(FindDeep(slider, "GUI_slider_left"), FindDeep(fovEnum.transform, "GUI_enum_left"));
				CopyButtonArt(FindDeep(slider, "GUI_slider_right"), FindDeep(fovEnum.transform, "GUI_enum_right"));
			}
		}
		AddClone(clones, m_LayoutOptControls, "Invert_Label", "AimAssist_Label");
		AddClone(clones, m_LayoutOptControls, "InvertY_Switch", s_AimAssistSwitchName);
		return clones;
	}

	private GameObject AddClone(List<KeyValuePair<GUIBase_Layout, GameObject>> clones, GUIBase_Layout layout, string sourceName, string newName)
	{
		GameObject clone = CloneWidget(layout, sourceName, newName);
		if (clone != null)
		{
			clones.Add(new KeyValuePair<GUIBase_Layout, GameObject>(layout, clone));
		}
		return clone;
	}

	private void CreateTabs(List<KeyValuePair<GUIBase_Layout, GameObject>> clones)
	{
		Transform source = FindDeep(m_LayoutOptControls.transform, s_CustomiseButtonName);
		Transform layerReference = FindDeep(m_LayoutOptButtons.transform, s_ButtonOptNextButtonName);
		if (source == null || layerReference == null)
		{
			Debug.LogError("GuiOptionsMenu: tab source buttons are missing");
			return;
		}
		GUIBase_Widget referenceWidget = layerReference.GetComponent<GUIBase_Widget>();
		GUIBase_Label referenceLabel = layerReference.GetComponentInChildren<GUIBase_Label>();
		int buttonLayer = (referenceWidget != null) ? referenceWidget.m_GuiWidgetLayer : 1;
		int labelLayer = (referenceLabel != null) ? referenceLabel.GetComponent<GUIBase_Widget>().m_GuiWidgetLayer : (buttonLayer + 1);
		for (int i = 0; i < 4; i++)
		{
			GameObject tab = Object.Instantiate(source.gameObject, m_LayoutOptButtons.transform, false);
			tab.name = "Tab_" + s_CategoryNames[i];
			tab.transform.localScale = new Vector3(TabScale, TabScale, 1f);
			foreach (GUIBase_Widget w in tab.GetComponentsInChildren<GUIBase_Widget>(true))
			{
				if (w.GetComponent<GUIBase_Label>() != null)
				{
					w.m_GuiWidgetLayer = labelLayer;
				}
				else
				{
					w.m_Width = TabWidth;
					w.m_Height = TabHeight;
					w.m_GuiWidgetLayer = buttonLayer;
				}
			}
			SetLayoutPosition(tab.transform, m_LayoutOptButtons, 960f + ((float)i - 1.5f) * TabSpacing, TabY);
			clones.Add(new KeyValuePair<GUIBase_Layout, GameObject>(m_LayoutOptButtons, tab));
		}
	}

	private void PrepareResolutionEnum(GameObject enumObject)
	{
		BuildResolutionList();
		m_ResolutionValueLabel = PrepareValueEnum(enumObject, m_Resolutions.Count, m_ResolutionIndex);
	}

	private static GUIBase_Label PrepareValueEnum(GameObject enumObject, int count, int initIndex)
	{
		GUIBase_Enum enumComponent = enumObject.GetComponent<GUIBase_Enum>();
		GUIBase_Widget valueWidget = null;
		foreach (GUIBase_Widget w in enumComponent.m_EnumWidgets)
		{
			if (w == null)
			{
				continue;
			}
			if (valueWidget == null)
			{
				valueWidget = w;
			}
			else if (w != valueWidget)
			{
				Object.DestroyImmediate(w.gameObject);
			}
		}
		GUIBase_Widget[] values = new GUIBase_Widget[Mathf.Max(1, count)];
		for (int i = 0; i < values.Length; i++)
		{
			values[i] = valueWidget;
		}
		enumComponent.m_EnumWidgets = values;
		enumComponent.m_InitValue = initIndex;
		return (valueWidget != null) ? valueWidget.GetComponent<GUIBase_Label>() : null;
	}

	private static void CopyButtonArt(Transform from, Transform to)
	{
		if (from == null || to == null)
		{
			return;
		}
		GUIBase_Widget[] source = from.GetComponentsInChildren<GUIBase_Widget>(true);
		GUIBase_Widget[] target = to.GetComponentsInChildren<GUIBase_Widget>(true);
		for (int i = 0; i < source.Length && i < target.Length; i++)
		{
			target[i].m_Material = source[i].m_Material;
			target[i].m_InTexPos = source[i].m_InTexPos;
			target[i].m_InTexSize = source[i].m_InTexSize;
			target[i].m_Width = source[i].m_Width;
			target[i].m_Height = source[i].m_Height;
		}
	}

	private void BuildResolutionList()
	{
		m_Resolutions.Clear();
		foreach (Resolution r in Screen.resolutions)
		{
			Vector2 size = new Vector2(r.width, r.height);
			if (r.width >= 800 && r.height >= 600 && !m_Resolutions.Contains(size))
			{
				m_Resolutions.Add(size);
			}
		}
		Vector2 current = new Vector2(Screen.width, Screen.height);
		if (!m_Resolutions.Contains(current))
		{
			m_Resolutions.Add(current);
		}
		m_Resolutions.Sort(delegate(Vector2 a, Vector2 b)
		{
			int result = a.x.CompareTo(b.x);
			return (result != 0) ? result : a.y.CompareTo(b.y);
		});
		m_ResolutionIndex = m_Resolutions.IndexOf(current);
	}

	private static void SetLayoutPosition(Transform t, GUIBase_Layout layout, float x, float y)
	{
		Vector3 current = layout.transform.InverseTransformPoint(t.position);
		t.position = layout.transform.TransformPoint(new Vector3(x, y, current.z));
	}

	private static void SetLayoutY(Transform t, GUIBase_Layout layout, float y)
	{
		Vector3 current = layout.transform.InverseTransformPoint(t.position);
		SetLayoutPosition(t, layout, current.x, y);
	}

	private GUIBase_Widget GetWidget(GUIBase_Layout layout, string name)
	{
		return layout.GetWidget(name, false);
	}

	private void RegisterDelegates()
	{
		GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptButtons, s_ButtonBackName, null, OnTouchOptionsButtonBack);
		GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptButtons, s_ButtonOptPrevButtonName, null, OnTouchButtonOptPrev);
		GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptButtons, s_ButtonOptNextButtonName, null, OnTouchButtonOptNext);
		GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptButtons, s_ButtonOptResetButtonName, null, OnTouchButtonOptReset);
		for (int i = 0; i < 4; i++)
		{
			E_Category category = (E_Category)i;
			if (GetWidget(m_LayoutOptButtons, "Tab_" + s_CategoryNames[i]) != null)
			{
				m_TabButtons[i] = GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptButtons, "Tab_" + s_CategoryNames[i], null, delegate(bool inside)
				{
					if (inside)
					{
						SelectCategory(category);
					}
				});
				if (m_TabButtons[i] != null)
				{
					m_TabButtons[i].stayDown = true;
				}
			}
		}
		m_SliderMusic = GuiBaseUtils.RegisterSliderDelegate(m_LayoutOptSounds, s_SliderMusicName, OnMusicSliderChange);
		if (GetWidget(m_LayoutOptSounds, s_SliderSfxName) != null)
		{
			m_SliderSfx = GuiBaseUtils.RegisterSliderDelegate(m_LayoutOptSounds, s_SliderSfxName, OnSfxSliderChange);
		}
		m_SliderSensitivity = GuiBaseUtils.RegisterSliderDelegate(m_LayoutOptControls, s_SliderSensitivityName, OnSensitivitySliderChange);
		m_SwitchYAxis = GuiBaseUtils.RegisterSwitchDelegate(m_LayoutOptControls, s_SwitchInvertYName, OnInvertYChange);
		m_SwitchLefthanded = GuiBaseUtils.RegisterSwitchDelegate(m_LayoutOptControls, s_SwitchLefthandedName, OnLefthandedChange);
		m_ControlSchemeEnum = GuiBaseUtils.PrepareEnum(m_LayoutOptControls, s_ControlsSchemeName, OnControlSchemeChanged);
		m_ControlSchemeEnum.SetValue((int)GuiOptions.m_ControlScheme);
		m_GraphicEnum = GuiBaseUtils.PrepareEnum(m_LayoutOptSounds, "GraphDetails_Enum", OnGraphicChanged);
		m_GraphicEnum.SetValue(GuiOptions.graphicDetail);
		GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptSounds, "DetectGraphic_Button", null, OnDetectGraphicButton);
		m_MusicOn_Switch = GuiBaseUtils.RegisterSwitchDelegate(m_LayoutOptSounds, "MusicOn_Switch", OnMusicOnChange);
		m_CustomiseButton = GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptControls, s_CustomiseButtonName, null, CustomiseButtonDelegate);
		m_GpadButton = GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptControls, s_GamepadButtonName, null, GamepadButtonDelegate);
		if (GetWidget(m_LayoutOptSounds, s_ResolutionEnumName) != null)
		{
			m_ResolutionEnum = GuiBaseUtils.PrepareEnum(m_LayoutOptSounds, s_ResolutionEnumName, OnResolutionChanged);
		}
		if (GetWidget(m_LayoutOptSounds, s_FullscreenSwitchName) != null)
		{
			m_FullscreenSwitch = GuiBaseUtils.RegisterSwitchDelegate(m_LayoutOptSounds, s_FullscreenSwitchName, OnFullscreenChange);
		}
		if (GetWidget(m_LayoutOptSounds, s_VSyncSwitchName) != null)
		{
			m_VSyncSwitch = GuiBaseUtils.RegisterSwitchDelegate(m_LayoutOptSounds, s_VSyncSwitchName, OnVSyncChange);
		}
		if (GetWidget(m_LayoutOptControls, s_FovEnumName) != null)
		{
			m_FovEnum = GuiBaseUtils.PrepareEnum(m_LayoutOptControls, s_FovEnumName, OnFovChanged);
		}
		if (GetWidget(m_LayoutOptControls, s_AimAssistSwitchName) != null)
		{
			m_AimAssistSwitch = GuiBaseUtils.RegisterSwitchDelegate(m_LayoutOptControls, s_AimAssistSwitchName, OnAimAssistChange);
		}
		GUIBase_Pivot pivot = MFGuiManager.Instance.GetPivot("MainHelp");
		if (!IsIngameMenu)
		{
			m_HelpLayout = pivot.GetLayout("01Buttons_Layout");
			if (Game.Instance.IsXperiaPlay)
			{
				m_HelpLayout = pivot.GetLayout("Xperia_Layout");
			}
			GuiBaseUtils.RegisterButtonDelegate(m_HelpLayout, "Back_Button", null, OnBackFromHelp);
			m_HelpButton = GuiBaseUtils.RegisterButtonDelegate(m_LayoutOptControls, "Help_Button", null, HelpButtonDelegate);
		}
	}

	private void SetLabelText(GUIBase_Layout layout, string widgetName, string text)
	{
		GUIBase_Widget widget = GetWidget(layout, widgetName);
		GUIBase_Label label = (widget != null) ? widget.GetComponent<GUIBase_Label>() : null;
		if (label != null)
		{
			label.SetNewText(text);
		}
	}

	private void SetupTexts()
	{
		for (int i = 0; i < 4; i++)
		{
			if (m_TabButtons[i] != null)
			{
				foreach (GUIBase_Label label in m_TabButtons[i].GetComponentsInChildren<GUIBase_Label>(true))
				{
					label.SetNewText(s_CategoryNames[i]);
				}
			}
		}
		SetLabelText(m_LayoutOptSounds, "Resolution_Label", "RESOLUTION");
		SetLabelText(m_LayoutOptSounds, "Fullscreen_Label", "FULLSCREEN");
		SetLabelText(m_LayoutOptSounds, "VSync_Label", "VSYNC");
		SetLabelText(m_LayoutOptControls, "AimAssist_Label", "IRON SIGHT AIM ASSIST");
		SetLabelText(m_LayoutOptControls, "Fov_Label", "FIELD OF VIEW");
		foreach (GUIBase_Layout layout in new GUIBase_Layout[2] { m_LayoutOptControls, m_LayoutOptSounds })
		{
			Transform bg = FindDeep(layout.transform, "Bg_Pivot");
			GUIBase_Label header = (bg != null) ? bg.GetComponentInChildren<GUIBase_Label>() : null;
			if (header != null)
			{
				header.SetNewText("OPTIONS");
			}
		}
		UpdateResolutionLabel();
		UpdateFovLabel();
	}

	private void AddRow(E_Category category, GUIBase_Layout layout, float y, RowCondition condition, params string[] widgetNames)
	{
		AddRowAt(category, layout, null, y, condition, widgetNames);
	}

	private void AddRowAt(E_Category category, GUIBase_Layout layout, float? x, float y, RowCondition condition, params string[] widgetNames)
	{
		List<GUIBase_Widget> widgets = new List<GUIBase_Widget>();
		foreach (string name in widgetNames)
		{
			GUIBase_Widget w = GetWidget(layout, name);
			if (w == null)
			{
				continue;
			}
			if (x.HasValue)
			{
				SetLayoutPosition(w.transform, layout, x.Value, y);
			}
			else
			{
				SetLayoutY(w.transform, layout, y);
			}
			widgets.Add(w);
		}
		if (widgets.Count > 0)
		{
			Row row = new Row();
			row.Category = category;
			row.Layout = layout;
			row.Widgets = widgets.ToArray();
			row.Condition = condition;
			m_Rows.Add(row);
		}
	}

	private static float RowY(int index)
	{
		return FirstRowY + (float)index * RowStep;
	}

	private void ArrangeRows()
	{
		m_Rows.Clear();
		RowCondition outOfMission = () => !IsIngameMenu;
		// Display
		AddRow(E_Category.Display, m_LayoutOptSounds, RowY(0), null, "Resolution_Label", s_ResolutionEnumName);
		AddRow(E_Category.Display, m_LayoutOptSounds, RowY(1), null, "Fullscreen_Label", s_FullscreenSwitchName);
		AddRow(E_Category.Display, m_LayoutOptSounds, RowY(2), null, "VSync_Label", s_VSyncSwitchName);
		// Graphics detail can't change mid-mission, as in the original menu.
		AddRow(E_Category.Display, m_LayoutOptSounds, RowY(3), outOfMission, "Graphic_Label", "GraphDetails_Enum");
		AddRow(E_Category.Display, m_LayoutOptSounds, RowY(4), outOfMission, "DetectGraphic_Button");
		// Controls
		AddRow(E_Category.Controls, m_LayoutOptControls, RowY(0), null, "Sens_Label", s_SliderSensitivityName);
		AddRow(E_Category.Controls, m_LayoutOptControls, RowY(1), null, "Invert_Label", s_SwitchInvertYName);
		// Control scheme picks a touch move pad, so it only exists on mobile; the rows below close the gap on PC.
		int controlsRow = 2;
		if (Application.isMobilePlatform)
		{
			AddRow(E_Category.Controls, m_LayoutOptControls, RowY(controlsRow++), null, "Control_Label", s_ControlsSchemeName);
		}
		else
		{
			AddRow(E_Category.Controls, m_LayoutOptControls, RowY(controlsRow), () => false, "Control_Label", s_ControlsSchemeName);
		}
		bool mobile = Application.isMobilePlatform;
		AddRowAt(E_Category.Controls, m_LayoutOptControls, 650f, RowY(controlsRow) + 10f, () => mobile && CustomiseEnabled, s_CustomiseButtonName);
		AddRowAt(E_Category.Controls, m_LayoutOptControls, mobile ? 1270f : 960f, RowY(controlsRow) + 10f, () => Game.IsGamepadConnected(), s_GamepadButtonName);
		AddRowAt(E_Category.Controls, m_LayoutOptControls, 960f, RowY(controlsRow + 1) + 15f, outOfMission, "Help_Button");
		// Gameplay
		AddRow(E_Category.Gameplay, m_LayoutOptControls, RowY(0), null, "Fov_Label", s_FovEnumName);
		AddRow(E_Category.Gameplay, m_LayoutOptControls, RowY(1), null, "AimAssist_Label", s_AimAssistSwitchName);
		// Left-hand aiming only rearranges touch controls, so it is hidden on PC.
		AddRow(E_Category.Gameplay, m_LayoutOptControls, RowY(2), () => Application.isMobilePlatform, "Lefthanded_Label", s_SwitchLefthandedName);
		// Sound
		AddRow(E_Category.Sound, m_LayoutOptSounds, RowY(0), null, "MusicOn_Label", "MusicOn_Switch");
		AddRow(E_Category.Sound, m_LayoutOptSounds, RowY(1), null, "Mus_Label", s_SliderMusicName);
		AddRow(E_Category.Sound, m_LayoutOptSounds, RowY(2), null, "Sfx_Label", s_SliderSfxName);
		m_AlwaysHidden.Clear();
		foreach (string name in new string[2] { s_ButtonOptPrevButtonName, s_ButtonOptNextButtonName })
		{
			GUIBase_Widget w = GetWidget(m_LayoutOptButtons, name);
			if (w != null)
			{
				m_AlwaysHidden.Add(w);
			}
		}
	}

	private void ApplyOptionsToWidgets()
	{
		m_SliderMusic.SetValue(GuiOptions.musicVolume);
		if (m_SliderSfx != null)
		{
			m_SliderSfx.SetValue(GuiOptions.sfxVolume);
		}
		m_SliderSensitivity.SetValue(GuiOptions.sensitivity);
		m_SwitchYAxis.SetValue(GuiOptions.invertYAxis);
		m_SwitchLefthanded.SetValue(GuiOptions.leftHandAiming);
		m_ControlSchemeEnum.SetValue((int)GuiOptions.m_ControlScheme);
		m_GraphicEnum.SetValue(GuiOptions.graphicDetail);
		if (m_MusicOn_Switch != null)
		{
			m_MusicOn_Switch.SetValue(GuiOptions.musicOn);
		}
		if (m_ResolutionEnum != null)
		{
			m_ResolutionEnum.SetValue(m_ResolutionIndex);
			UpdateResolutionLabel();
		}
		if (m_FullscreenSwitch != null)
		{
			m_FullscreenSwitch.SetValue(Screen.fullScreen);
		}
		if (m_VSyncSwitch != null)
		{
			m_VSyncSwitch.SetValue(GuiOptions.vSync);
		}
		if (m_AimAssistSwitch != null)
		{
			m_AimAssistSwitch.SetValue(GuiOptions.ironSightAimAssist);
		}
		if (m_FovEnum != null)
		{
			m_FovIndex = GuiOptions.fieldOfView - GuiOptions.MinFieldOfView;
			m_FovEnum.SetValue(m_FovIndex);
			UpdateFovLabel();
		}
		if ((bool)Player.Instance)
		{
			Player.Instance.Controls.TouchControls.OnControlSchemeChange();
		}
	}

	private void SelectCategory(E_Category category)
	{
		m_CurrentCategory = category;
		ShowCurrentCategory();
	}

	private void ShowCurrentCategory()
	{
		bool soundsLayout = m_CurrentCategory == E_Category.Display || m_CurrentCategory == E_Category.Sound;
		GUIBase_Layout active = (!soundsLayout) ? m_LayoutOptControls : m_LayoutOptSounds;
		MFGuiManager.Instance.ShowLayout(m_LayoutOptControls, !soundsLayout);
		MFGuiManager.Instance.ShowLayout(m_LayoutOptSounds, soundsLayout);
		foreach (Row row in m_Rows)
		{
			if (row.Layout != active)
			{
				continue;
			}
			bool visible = row.Category == m_CurrentCategory && (row.Condition == null || row.Condition());
			if (!visible)
			{
				foreach (GUIBase_Widget w in row.Widgets)
				{
					w.Show(false, true);
				}
			}
		}
		for (int i = 0; i < 4; i++)
		{
			if (m_TabButtons[i] != null)
			{
				m_TabButtons[i].ForceDownStatus(i == (int)m_CurrentCategory);
			}
		}
	}

	private void ShowCurrentOptPage()
	{
		MFGuiManager.Instance.ShowPivot(m_PivotOpt, true);
		foreach (GUIBase_Widget w in m_AlwaysHidden)
		{
			w.Show(false, true);
		}
		if (m_FullscreenSwitch != null)
		{
			m_FullscreenSwitch.SetValue(Screen.fullScreen);
		}
		ShowCurrentCategory();
	}

	private void OnTouchButtonOptPrev(bool inside)
	{
		if (inside)
		{
			SelectCategory((E_Category)(((int)m_CurrentCategory + 3) % 4));
		}
	}

	private void OnTouchButtonOptNext(bool inside)
	{
		if (inside)
		{
			SelectCategory((E_Category)(((int)m_CurrentCategory + 1) % 4));
		}
	}

	private void UpdateResolutionLabel()
	{
		if (m_ResolutionValueLabel != null && m_ResolutionIndex >= 0 && m_ResolutionIndex < m_Resolutions.Count)
		{
			Vector2 r = m_Resolutions[m_ResolutionIndex];
			m_ResolutionValueLabel.SetNewText((int)r.x + " X " + (int)r.y);
		}
	}

	private void OnResolutionChanged(int val)
	{
		if (val < 0 || val >= m_Resolutions.Count)
		{
			return;
		}
		m_ResolutionIndex = val;
		UpdateResolutionLabel();
		Vector2 r = m_Resolutions[val];
		Screen.SetResolution((int)r.x, (int)r.y, Screen.fullScreen);
	}

	private void OnFullscreenChange(bool switchValue)
	{
		int width = Screen.width;
		int height = Screen.height;
		if (m_ResolutionIndex >= 0 && m_ResolutionIndex < m_Resolutions.Count)
		{
			width = (int)m_Resolutions[m_ResolutionIndex].x;
			height = (int)m_Resolutions[m_ResolutionIndex].y;
		}
		Screen.SetResolution(width, height, switchValue);
	}

	private void UpdateFovLabel()
	{
		if (m_FovValueLabel != null)
		{
			m_FovValueLabel.SetNewText((GuiOptions.MinFieldOfView + m_FovIndex).ToString());
		}
	}

	private void OnFovChanged(int val)
	{
		int last = GuiOptions.MaxFieldOfView - GuiOptions.MinFieldOfView;
		if (m_FovIndex == last && val == 0)
		{
			val = last;
		}
		else if (m_FovIndex == 0 && val == last)
		{
			val = 0;
		}
		if (m_FovEnum != null)
		{
			m_FovEnum.SetValue(val);
		}
		m_FovIndex = val;
		GuiOptions.fieldOfView = GuiOptions.MinFieldOfView + val;
		GuiOptions.ApplyFieldOfView();
		UpdateFovLabel();
	}

	private void OnVSyncChange(bool switchValue)
	{
		GuiOptions.vSync = switchValue;
		GuiOptions.ApplyVSync();
	}

	private void OnAimAssistChange(bool switchValue)
	{
		GuiOptions.ironSightAimAssist = switchValue;
	}

	private void OnMusicSliderChange(float val)
	{
		GuiOptions.musicVolume = val;
		if (MusicManager.Instance != null)
		{
			MusicManager.Instance.ApplyOptionsChange();
		}
	}

	private void OnSfxSliderChange(float val)
	{
		GuiOptions.sfxVolume = val;
		GuiOptions.ApplySfxVolume(true);
	}

	private void OnSensitivitySliderChange(float val)
	{
		GuiOptions.sensitivity = val;
	}

	private void OnInvertYChange(bool switchValue)
	{
		GuiOptions.invertYAxis = switchValue;
	}

	private void OnMusicOnChange(bool switchValue)
	{
		GuiOptions.musicOn = switchValue;
		if (MusicManager.Instance != null)
		{
			MusicManager.Instance.ApplyOptionsChange();
		}
	}

	private void OnLefthandedChange(bool switchValue)
	{
		GuiOptions.SetNewLeftHandAiming(switchValue);
	}

	private void OnTouchButtonOptReset(bool inside)
	{
		if (inside)
		{
			GuiOptions.ResetToDefaults();
			GuiOptions.ApplySfxVolume(true);
			GuiOptions.ApplyVSync();
			GuiOptions.ApplyFieldOfView();
			if (MusicManager.Instance != null)
			{
				MusicManager.Instance.ApplyOptionsChange();
			}
			ApplyOptionsToWidgets();
		}
	}

	private void OnTouchOptionsButtonBack(bool inside)
	{
		if (inside)
		{
			GuiOptions.Save();
			if (MusicManager.Instance != null)
			{
				MusicManager.Instance.ApplyOptionsChange();
			}
			Hide();
		}
	}

	private void OnControlSchemeChanged(int val)
	{
		GuiOptions.m_ControlScheme = (GuiOptions.E_ControlScheme)val;
		if ((bool)Player.Instance)
		{
			Player.Instance.Controls.TouchControls.OnControlSchemeChange();
		}
	}

	private void OnGraphicChanged(int val)
	{
		/*if (!GraphicsDetailsUtl.IsTegra3() && val == 3)
		{
			int num = 0;
			num = ((GuiOptions.graphicDetail == 0) ? 2 : 0);
			val = num;
			if (m_GraphicEnum != null)
			{
				m_GraphicEnum.SetValue(val);
			}
		}*/
		GuiOptions.graphicDetail = val;
		ApplyGraphicsOptions();
	}

	private void ApplyGraphicsOptions()
	{
		DeviceInfo.Initialize((DeviceInfo.Performance)GuiOptions.graphicDetail);
	}

	private void OnDetectGraphicButton(bool inside)
	{
		if (inside)
		{
			OnGraphicChanged(GuiOptions.GetDefaultGraphics());
			m_GraphicEnum.SetValue(GuiOptions.graphicDetail);
		}
	}

	private void CustomiseButtonDelegate(bool inside)
	{
		if (inside)
		{
			MFGuiManager.Instance.ShowPivot(m_PivotOpt, false);
			GuiCustomizeControls.Instance.Show();
		}
	}

	private void GamepadButtonDelegate(bool inside)
	{
		if (inside)
		{
			MFGuiManager.Instance.ShowPivot(m_PivotOpt, false);
			custom_inputs.Instance.m_OnHideDelegate = OnGamepadConfigHide;
			custom_inputs.Instance.ShowConfig();
		}
	}

	private void HelpButtonDelegate(bool inside)
	{
		if (inside)
		{
			if (Game.Instance.IsMogaConnected)
			{
				GuiMogaPopup.Instance.ShowHelp(Game.Instance.IsMogaPro);
			}
			else if (custom_inputs.IsNVidiaShield())
			{
				GuiNvidiaShieldHelp.Instance.Show(OnShieldHelpClose, false);
				m_PivotOpt.EnableControls(false);
			}
			else
			{
				MFGuiManager.Instance.ShowLayout(m_HelpLayout, true);
				m_PivotOpt.EnableControls(false);
			}
		}
	}

	private void OnBackFromHelp(bool inside)
	{
		if (inside)
		{
			MFGuiManager.Instance.ShowLayout(m_HelpLayout, false);
			m_PivotOpt.EnableControls(true);
		}
	}

	private void OnShieldHelpClose(bool inside)
	{
		m_PivotOpt.EnableControls(true);
	}

	private void OnCustomizeHide()
	{
		Show();
	}

	private void OnGamepadConfigHide()
	{
		Show();
	}

	private void Hide()
	{
		MFGuiManager.Instance.ShowPivot(m_PivotOpt, false);
		m_RunDelegateAfterPivotHide = true;
	}

	public void Show()
	{
		if (!m_IsInitialized)
		{
			m_ShowPending = true;
			return;
		}
		ShowCurrentOptPage();
	}
}
