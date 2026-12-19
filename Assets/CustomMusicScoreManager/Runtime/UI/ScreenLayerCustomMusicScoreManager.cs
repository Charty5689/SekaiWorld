using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Cysharp.Threading.Tasks;
using Sekai.Live;
using Sekai.MusicScoreMaker.Common;
using Sekai.MusicScoreMaker.Ingame.Models;
using Sekai.MusicScoreMaker.Ingame.Presenters;
using SFB;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Sekai.CustomMusicScoreManager
{
	public sealed class ScreenLayerCustomMusicScoreManager : ScreenLayer
	{
		public override bool EnableBlur => false;

		[SerializeField]
		private RowView rowViewPrefab;
		[SerializeField]
		private SettingsView settingsViewPrefab;
		private const int MaxManifestFieldColumnCount = 3;

		private const float ManifestFieldMinWidth = 300f;

		private const float ManifestFieldSpacingX = 22f;

		private const float ManifestFieldLeftPadding = 20f;

		private const float ManifestFieldRightScrollPadding = 44f;

		private const float ActionButtonWidth = 196f;

		private const float ActionButtonHeight = 54f;

		private const float ActionButtonSpacing = 12f;

		private const float ActionButtonsTop = 256f;

		private const float ActionButtonsToFormGap = 22f;

		private const float ManifestFormBottom = 112f;

		private const float BestResultPreferredWidth = 500f;

		private const float BestResultMinWidth = 420f;

		private const float BestResultHeight = 168f;

		private const float BestResultTop = 28f;

		private const float BestResultRight = 28f;

		private const float BestResultGap = 24f;

		private static readonly string[] DifficultyTypes =
		{
			"easy",
			"normal",
			"hard",
			"expert",
			"master",
			"append"
		};

		private static readonly string[] DifficultyDisplayNames =
		{
			"EASY",
			"NORMAL",
			"HARD",
			"EXPERT",
			"MASTER",
			"APPEND"
		};

		private readonly List<RowView> _rows = new List<RowView>();
		private RectTransform _listContent;
		private RectTransform _actionButtonsContent;
		private ScrollRect _manifestFormScroll;
		private RectTransform _manifestFormScrollRect;
		private RectTransform _manifestFieldGrid;
		private GridLayoutGroup _manifestFieldLayout;
		private HorizontalLayoutGroup _actionButtonsLayout;
		private TextMeshProUGUI _emptyText;
		private TextMeshProUGUI _statusText;
		private RectTransform _detailPanel;
		private TextMeshProUGUI _detailTitle;
		private TextMeshProUGUI _detailMeta;
		private TextMeshProUGUI _detailStatus;
		private RectTransform _bestResultPanel;
		private TextMeshProUGUI _bestResultLeftText;
		private TextMeshProUGUI _bestResultRightText;
		private Image _jacketImage;
		private Button _editButton;
		private Button _playButton;
		private Button _autoButton;
		private Button _APAutoButton;
		private Button _duplicateButton;
		private Button _deleteButton;
		private Button _exportButton;
		private Button _saveManifestButton;
		private Button _audioSelectButton;
		private Button _jacketSelectButton;
		private Button _scoreSelectButton;
		private Button _videoSelectButton;
		private SettingsView _settingsView;
		private TMP_InputField _titleInput;
		private TMP_InputField _scoreTitleInput;
		private TMP_InputField _userInput;
		private TMP_InputField _composerInput;
		private TMP_InputField _lyricistInput;
		private TMP_InputField _arrangerInput;
		private TMP_InputField _singerInput;
		private TMP_InputField _collaborationLabelInput;
		private TMP_InputField _descriptionInput;
		private RectTransform _difficultyFieldRect;
		private TextMeshProUGUI _difficultyLabel;
		private Button _difficultyButton;
		private int _difficultyIndex = 4;
		private TMP_InputField _levelInput;
		private TMP_InputField _durationInput;
		private TMP_InputField _fillerInput;
		private TMP_InputField _audioInput;
		private TMP_InputField _jacketInput;
		private TMP_InputField _scoreInput;
		private TMP_InputField _videoInput;
		private IReadOnlyList<CustomMusicScoreManagerItem> _items = Array.Empty<CustomMusicScoreManagerItem>();
		private CustomMusicScoreManagerItem _selected;
		private Sprite _jacketSprite;

		protected override void Awake()
		{
			base.Awake();
			BuildView();
		}

		protected override void OnBoot(BootArgBase bootData)
		{
			RefreshList();
		}

		protected override void OnScreenStart()
		{
			RefreshList();
		}

		private void LateUpdate()
		{
			UpdateActionButtonLayout();
			UpdateManifestFieldLayout();
			UpdateDetailHeaderLayout();
		}

		protected override void OnExited()
		{
			ClearLoadedJacket();
			base.OnExited();
		}

		private void BuildView()
		{
			RectTransform root = GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>();
			Stretch(root);

			Image background = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
			background.color = new Color32(21, 25, 31, 255);

			RectTransform topBar = CreatePanel("TopBar", root, new Color32(31, 37, 45, 255));
			SetStretchTop(topBar, 0f, 0f, 0f, 108f);

			TextMeshProUGUI title = UI.CreateText("Title", topBar, $"SekaiWorld {Application.version}", 40, FontStyles.Bold, TextAlignmentOptions.Left);
			UI.SetAnchor(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(560f, 0f));

			RectTransform toolbar = CreateRect("Toolbar", topBar);
			UI.SetAnchor(toolbar, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(980f, 0f));
			HorizontalLayoutGroup toolbarLayout = toolbar.gameObject.AddComponent<HorizontalLayoutGroup>();
			toolbarLayout.childAlignment = TextAnchor.MiddleRight;
			toolbarLayout.childControlWidth = false;
			toolbarLayout.childControlHeight = false;
			toolbarLayout.spacing = 14f;
			CreateButton("SettingsButton", toolbar, "Settings", OpenSettings, 150f, 56f);
			CreateButton("RefreshButton", toolbar, "Refresh", RefreshList, 150f, 56f);
			CreateButton("NewButton", toolbar, "New", CreateEntry, 132f, 56f);
			CreateButton("ImportButton", toolbar, "Import", ImportEntry, 150f, 56f);

			RectTransform body = CreateRect("Body", root);
			SetStretchOffsets(body, 28f, 28f, 28f, 136f);

			RectTransform listPanel = CreatePanel("ListPanel", body, new Color32(26, 31, 38, 255));
			UI.SetAnchor(listPanel, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(620f, 0f));

			RectTransform listHeader = CreateRect("ListHeader", listPanel);
			SetStretchTop(listHeader, 18f, 20f, 18f, 50f);
			TextMeshProUGUI listTitle = UI.CreateText("ListTitle", listHeader, "Local Scores", 26, FontStyles.Bold, TextAlignmentOptions.Left);
			Stretch(listTitle.rectTransform);

			ScrollRect scrollRect = CreateScrollRect("ScoreScroll", listPanel, out _listContent);
			SetStretchOffsets(scrollRect.GetComponent<RectTransform>(), 16f, 16f, 16f, 88f);

			_emptyText = UI.CreateText("EmptyText", listPanel, "There insn't a score file for this custom score.", 24, FontStyles.Normal, TextAlignmentOptions.Center);
			SetStretchOffsets(_emptyText.rectTransform, 28f, 100f, 28f, 100f);

			RectTransform detailPanel = CreatePanel("DetailPanel", body, new Color32(28, 34, 42, 255));
			_detailPanel = detailPanel;
			SetStretchOffsets(detailPanel, 688f, 0f, 0f, 0f);

			_jacketImage = CreateImage("Jacket", detailPanel, new Color32(42, 49, 58, 255));
			UI.SetAnchor(_jacketImage.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(200f, 200f));
			_jacketImage.preserveAspect = true;

			_detailTitle = UI.CreateText("DetailTitle", detailPanel, "Select a score file.", 38, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(_detailTitle.rectTransform, 252f, 30f, 30f, 54f);

			_detailMeta = UI.CreateText("DetailMeta", detailPanel, string.Empty, 22, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchTop(_detailMeta.rectTransform, 252f, 88f, 30f, 88f);

			_detailStatus = UI.CreateText("DetailStatus", detailPanel, string.Empty, 22, FontStyles.Bold, TextAlignmentOptions.Left);
			SetStretchTop(_detailStatus.rectTransform, 252f, 184f, 30f, 38f);

			_bestResultPanel = CreatePanel("BestResult", detailPanel, new Color32(22, 27, 34, 255));
			UI.SetAnchor(_bestResultPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BestResultRight, -BestResultTop), new Vector2(BestResultPreferredWidth, BestResultHeight));
			VerticalLayoutGroup bestResultLayout = _bestResultPanel.gameObject.AddComponent<VerticalLayoutGroup>();
			bestResultLayout.padding = new RectOffset(18, 18, 14, 14);
			bestResultLayout.spacing = 6f;
			bestResultLayout.childControlWidth = true;
			bestResultLayout.childControlHeight = true;
			bestResultLayout.childForceExpandWidth = true;
			bestResultLayout.childForceExpandHeight = false;
			TextMeshProUGUI bestResultTitle = UI.CreateText("Title", _bestResultPanel, "Best Results", 22, FontStyles.Bold, TextAlignmentOptions.Left);
			LayoutElement bestResultTitleLayout = bestResultTitle.gameObject.AddComponent<LayoutElement>();
			bestResultTitleLayout.minHeight = 30f;
			bestResultTitleLayout.preferredHeight = 30f;
			RectTransform bestResultContent = CreateRect("Content", _bestResultPanel);
			LayoutElement bestResultContentLayout = bestResultContent.gameObject.AddComponent<LayoutElement>();
			bestResultContentLayout.minHeight = 92f;
			bestResultContentLayout.preferredHeight = 92f;
			HorizontalLayoutGroup bestResultContentGroup = bestResultContent.gameObject.AddComponent<HorizontalLayoutGroup>();
			bestResultContentGroup.spacing = 24f;
			bestResultContentGroup.childControlWidth = true;
			bestResultContentGroup.childControlHeight = true;
			bestResultContentGroup.childForceExpandWidth = true;
			bestResultContentGroup.childForceExpandHeight = true;
			_bestResultLeftText = UI.CreateText("LeftText", bestResultContent, string.Empty, 18, FontStyles.Normal, TextAlignmentOptions.Left);
			_bestResultLeftText.enableWordWrapping = false;
			_bestResultLeftText.overflowMode = TextOverflowModes.Overflow;
			_bestResultLeftText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
			_bestResultRightText = UI.CreateText("RightText", bestResultContent, string.Empty, 18, FontStyles.Normal, TextAlignmentOptions.Left);
			_bestResultRightText.enableWordWrapping = false;
			_bestResultRightText.overflowMode = TextOverflowModes.Overflow;
			_bestResultRightText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
			_bestResultPanel.gameObject.SetActive(false);

			RectTransform actionButtons = CreateRect("ActionButtons", detailPanel);
			SetStretchTop(actionButtons, 28f, ActionButtonsTop, 28f, ActionButtonHeight);
			_actionButtonsContent = actionButtons;
			_actionButtonsLayout = actionButtons.gameObject.AddComponent<HorizontalLayoutGroup>();
			_actionButtonsLayout.spacing = ActionButtonSpacing;
			_actionButtonsLayout.childAlignment = TextAnchor.MiddleLeft;
			_actionButtonsLayout.childControlWidth = true;
			_actionButtonsLayout.childControlHeight = true;
			_actionButtonsLayout.childForceExpandWidth = true;
			_actionButtonsLayout.childForceExpandHeight = false;
			_editButton = CreateButton("EditButton", actionButtons, "Editor", OpenEditor, ActionButtonWidth, ActionButtonHeight);
			_playButton = CreateButton("PlayButton", actionButtons, "Play", PlaySelected, ActionButtonWidth, ActionButtonHeight);
			_autoButton = CreateButton("AutoButton", actionButtons, "AUTO", AutoPlaySelected, ActionButtonWidth, ActionButtonHeight);
			_APAutoButton = CreateButton("APAutoButton", actionButtons, "AP AUTO", APAutoPlaySelected, ActionButtonWidth, ActionButtonHeight);
			_duplicateButton = CreateButton("DuplicateButton", actionButtons, "Duplicate", DuplicateSelected, ActionButtonWidth, ActionButtonHeight);
			_exportButton = CreateButton("ExportButton", actionButtons, "Export ZIP", ExportSelected, ActionButtonWidth, ActionButtonHeight);
			_deleteButton = CreateButton("DeleteButton", actionButtons, "Delete", DeleteSelected, ActionButtonWidth, ActionButtonHeight, new Color32(110, 49, 57, 255));

			ScrollRect formScroll = CreateMaskedScrollRect("ManifestFormScroll", detailPanel, out RectTransform form);
			_manifestFormScroll = formScroll;
			_manifestFormScrollRect = formScroll.GetComponent<RectTransform>();
			SetStretchOffsets(_manifestFormScrollRect, 28f, ManifestFormBottom, 28f, ActionButtonsTop + ActionButtonHeight + ActionButtonsToFormGap);
			VerticalLayoutGroup formLayout = form.gameObject.AddComponent<VerticalLayoutGroup>();
			formLayout.spacing = 14f;
			formLayout.padding = new RectOffset(Mathf.RoundToInt(ManifestFieldLeftPadding), Mathf.RoundToInt(ManifestFieldRightScrollPadding), 20, 20);
			formLayout.childControlWidth = true;
			formLayout.childControlHeight = false;
			ContentSizeFitter formFitter = form.gameObject.AddComponent<ContentSizeFitter>();
			formFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_manifestFieldGrid = CreateRect("FieldGrid", form);
			_manifestFieldLayout = _manifestFieldGrid.gameObject.AddComponent<GridLayoutGroup>();
			_manifestFieldLayout.cellSize = new Vector2(ManifestFieldMinWidth, 116f);
			_manifestFieldLayout.spacing = new Vector2(ManifestFieldSpacingX, 20f);
			_manifestFieldLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
			_manifestFieldLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
			_manifestFieldLayout.constraintCount = MaxManifestFieldColumnCount;
			ContentSizeFitter fieldFitter = _manifestFieldGrid.gameObject.AddComponent<ContentSizeFitter>();
			fieldFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_titleInput = CreateInputField(_manifestFieldGrid, "Title", "title");
			_scoreTitleInput = CreateInputField(_manifestFieldGrid, "Custom Score Title", "scoreTitle");
			_userInput = CreateInputField(_manifestFieldGrid, "Username", "userName");
			_audioInput = CreateInputField(_manifestFieldGrid, "Audio", "audioFileName", ReplaceSelectedAudio, out _audioSelectButton);
			_jacketInput = CreateInputField(_manifestFieldGrid, "Jacket", "jacketFileName", ReplaceSelectedJacket, out _jacketSelectButton);
			_scoreInput = CreateInputField(_manifestFieldGrid, "Score", "scoreFileName", ReplaceSelectedScore, out _scoreSelectButton);
			_videoInput = CreateInputField(_manifestFieldGrid, "2DMV", "videoFileName", ReplaceSelectedVideo, out _videoSelectButton);
			_fillerInput = CreateInputField(_manifestFieldGrid, "Delay", "fillerSec");
			_durationInput = CreateInputField(_manifestFieldGrid, "Editor Duration", "secForMusicScoreMaker");
			_difficultyButton = CreateDifficultySelector(_manifestFieldGrid);
			_levelInput = CreateInputField(_manifestFieldGrid, "Level", "playLevel");
			_composerInput = CreateInputField(_manifestFieldGrid, "Composer", "composer");
			_lyricistInput = CreateInputField(_manifestFieldGrid, "Lyrics", "lyricist");
			_arrangerInput = CreateInputField(_manifestFieldGrid, "Arrangement", "arranger");
			_singerInput = CreateInputField(_manifestFieldGrid, "Vocals", "singer");
			_collaborationLabelInput = CreateInputField(_manifestFieldGrid, "Collaboraton Label", "collaborationLabel");
			_descriptionInput = CreateInputField(_manifestFieldGrid, "Description", "description");
			RectTransform saveRow = CreateRect("SaveManifestRow", detailPanel);
			SetStretchBottom(saveRow, 28f, 28f, 28f, 64f);
			HorizontalLayoutGroup saveRowGroup = saveRow.gameObject.AddComponent<HorizontalLayoutGroup>();
			saveRowGroup.childControlWidth = true;
			saveRowGroup.childControlHeight = true;
			saveRowGroup.childForceExpandWidth = false;
			saveRowGroup.childForceExpandHeight = false;
			saveRowGroup.childAlignment = TextAnchor.MiddleLeft;
			_saveManifestButton = CreateButton("SaveManifestButton", saveRow, "Save Changes", SaveSelectedManifest, 230f, 58f);
			_statusText = UI.CreateText("StatusText", saveRow, string.Empty, 21, FontStyles.Normal, TextAlignmentOptions.Right);
			_statusText.raycastTarget = false;
			LayoutElement statusLayout = _statusText.gameObject.AddComponent<LayoutElement>();
			statusLayout.flexibleWidth = 1f;
			statusLayout.minHeight = 58f;
			statusLayout.preferredHeight = 58f;

			BuildSettingsView(root);
			UpdateSelection(null);
		}

		private void BuildSettingsView(Transform root)
		{
			SettingsView settingsView = Instantiate(settingsViewPrefab, root);
			settingsView.Setup(LiveSettingData.LoadFromStorage());
			settingsView.Hide();
			_settingsView = settingsView;
		}

		private void OpenSettings()
		{
			_settingsView.Show();
		}

    private void UpdateManifestFieldLayout()
		{
			if (_manifestFieldGrid == null || _manifestFieldLayout == null)
			{
				return;
			}

			float availableWidth = GetManifestFieldAvailableWidth();
			if (availableWidth <= 0f)
			{
				return;
			}

			int columnCount = CalculateManifestColumnCount(availableWidth);
			float spacingWidth = _manifestFieldLayout.spacing.x * (columnCount - 1);
			float cellWidth = Mathf.Floor((availableWidth - spacingWidth) / columnCount);
			cellWidth = Mathf.Max(1f, cellWidth);
			Vector2 cellSize = _manifestFieldLayout.cellSize;
			bool gridWidthChanged = Mathf.Abs(_manifestFieldGrid.rect.width - availableWidth) > 0.5f;
			if (_manifestFieldLayout.constraintCount == columnCount && Mathf.Abs(cellSize.x - cellWidth) <= 0.5f && !gridWidthChanged)
			{
				return;
			}

			_manifestFieldGrid.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, availableWidth);
			_manifestFieldLayout.constraintCount = columnCount;
			_manifestFieldLayout.cellSize = new Vector2(cellWidth, cellSize.y);
			LayoutRebuilder.MarkLayoutForRebuild(_manifestFieldGrid);
			if (_manifestFieldGrid.parent is RectTransform parent)
			{
				LayoutRebuilder.MarkLayoutForRebuild(parent);
			}
		}

		private float GetManifestFieldAvailableWidth()
		{
			if (_manifestFormScroll != null && _manifestFormScroll.viewport != null)
			{
				return _manifestFormScroll.viewport.rect.width - ManifestFieldLeftPadding - ManifestFieldRightScrollPadding;
			}

			return _manifestFieldGrid.rect.width;
		}

		private void UpdateActionButtonLayout()
		{
			if (_actionButtonsContent == null || _actionButtonsLayout == null)
			{
				return;
			}

			float availableWidth = _actionButtonsContent.rect.width;
			if (availableWidth <= 0f)
			{
				return;
			}

			int childCount = _actionButtonsContent.childCount;
			if (childCount <= 0)
			{
				return;
			}

			float totalSpacing = ActionButtonSpacing * Mathf.Max(0, childCount - 1);
			float buttonWidth = Mathf.Max(1f, Mathf.Floor((availableWidth - totalSpacing) / childCount));
			bool layoutChanged = false;
			for (int i = 0; i < childCount; i++)
			{
				LayoutElement layoutElement = _actionButtonsContent.GetChild(i).GetComponent<LayoutElement>();
				if (layoutElement == null)
				{
					continue;
				}

				if (Mathf.Abs(layoutElement.minWidth - 1f) > 0.5f
					|| Mathf.Abs(layoutElement.preferredWidth - buttonWidth) > 0.5f
					|| Mathf.Abs(layoutElement.flexibleWidth - 1f) > 0.5f
					|| Mathf.Abs(layoutElement.minHeight - ActionButtonHeight) > 0.5f
					|| Mathf.Abs(layoutElement.preferredHeight - ActionButtonHeight) > 0.5f)
				{
					layoutElement.minWidth = 1f;
					layoutElement.preferredWidth = buttonWidth;
					layoutElement.flexibleWidth = 1f;
					layoutElement.preferredHeight = ActionButtonHeight;
					layoutElement.minHeight = ActionButtonHeight;
					layoutChanged = true;
				}
			}

			float actionHeight = ActionButtonHeight;
			float formTop = ActionButtonsTop + actionHeight + ActionButtonsToFormGap;
			bool actionHeightChanged = Mathf.Abs(_actionButtonsContent.rect.height - actionHeight) > 0.5f;
			bool formTopChanged = _manifestFormScrollRect != null && Mathf.Abs(_manifestFormScrollRect.offsetMax.y + formTop) > 0.5f;
			if (!layoutChanged && !actionHeightChanged && !formTopChanged)
			{
				return;
			}

			SetStretchTop(_actionButtonsContent, 28f, ActionButtonsTop, 28f, actionHeight);
			if (_manifestFormScrollRect != null)
			{
				SetStretchOffsets(_manifestFormScrollRect, 28f, ManifestFormBottom, 28f, formTop);
			}
			LayoutRebuilder.MarkLayoutForRebuild(_actionButtonsContent);
		}

		private void UpdateDetailHeaderLayout()
		{
			if (_detailPanel == null || _detailTitle == null || _detailMeta == null || _detailStatus == null)
			{
				return;
			}

			float panelWidth = _detailPanel.rect.width;
			if (panelWidth <= 0f)
			{
				return;
			}

			bool showBestResult = _selected != null && panelWidth >= 980f;
			float bestWidth = Mathf.Clamp(panelWidth * 0.36f, BestResultMinWidth, BestResultPreferredWidth);
			float textRight = showBestResult ? BestResultRight + bestWidth + BestResultGap : 30f;
			SetStretchTop(_detailTitle.rectTransform, 252f, 30f, textRight, 54f);
			SetStretchTop(_detailMeta.rectTransform, 252f, 88f, textRight, 88f);
			SetStretchTop(_detailStatus.rectTransform, 252f, 184f, textRight, 38f);

			if (_bestResultPanel == null)
			{
				return;
			}

			_bestResultPanel.gameObject.SetActive(showBestResult);
			if (!showBestResult)
			{
				return;
			}

			UI.SetAnchor(_bestResultPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BestResultRight, -BestResultTop), new Vector2(bestWidth, BestResultHeight));
		}

		private static int CalculateManifestColumnCount(float availableWidth)
		{
			for (int columns = MaxManifestFieldColumnCount; columns > 1; columns--)
			{
				float requiredWidth = ManifestFieldMinWidth * columns + ManifestFieldSpacingX * (columns - 1);
				if (availableWidth >= requiredWidth)
				{
					return columns;
				}
			}

			return 1;
		}

		private void RefreshList()
		{
			_items = CustomMusicScoreManagerService.LoadItems();
			foreach (RowView row in _rows)
			{
				row.Unload();
			}
			_rows.Clear();

			foreach (CustomMusicScoreManagerItem item in _items)
			{
				RowView row = Instantiate(rowViewPrefab, _listContent);
				row.Setup(item);
				row.Background.GetComponent<Button>().onClick.AddListener(() => UpdateSelection(item));
				_rows.Add(row);
			}

			_emptyText.gameObject.SetActive(_items.Count == 0);
			CustomMusicScoreManagerItem selected = null;
			if (_selected != null)
			{
				string selectedPath = _selected.Entry.RootDirectory;
				for (int i = 0; i < _items.Count; i++)
				{
					if (string.Equals(_items[i].Entry.RootDirectory, selectedPath, StringComparison.OrdinalIgnoreCase))
					{
						selected = _items[i];
						break;
					}
				}
			}
			UpdateSelection(selected ?? (_items.Count > 0 ? _items[0] : null));
			SetStatus("Loading Complete " + _items.Count.ToString(CultureInfo.InvariantCulture) + " score.");
		}

		private void UpdateSelection(CustomMusicScoreManagerItem item)
		{
			_selected = item;
			foreach (RowView row in _rows)
			{
				row.Background.color = row.Item == item ? new Color32(52, 91, 112, 255) : new Color32(39, 46, 55, 255);
			}

			bool hasSelection = item != null;
			_editButton.interactable = hasSelection && item.IsReadyForEdit;
			_playButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_autoButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_APAutoButton.interactable = hasSelection && item.HasScore && item.HasAudio;
			_duplicateButton.interactable = hasSelection;
			_deleteButton.interactable = hasSelection;
			_exportButton.interactable = hasSelection;
			_saveManifestButton.interactable = hasSelection;
			_audioSelectButton.interactable = hasSelection;
			_jacketSelectButton.interactable = hasSelection;
			_scoreSelectButton.interactable = hasSelection;
			_videoSelectButton.interactable = hasSelection;
			SetFormInteractable(hasSelection);

			if (!hasSelection)
			{
				_detailTitle.text = "Please select a score.";
				_detailMeta.text = string.Empty;
				_detailStatus.text = string.Empty;
				SetBestResultText(null);
				ClearLoadedJacket();
				ClearForm();
				return;
			}

			CustomMusicScoreManifest manifest = item.Entry.Manifest;
			_detailTitle.text = manifest.scoreTitle;
			_detailMeta.text = string.Format(
				CultureInfo.InvariantCulture,
				"Title：{0}\nID：{1}\nPath：{2}\nLast update：{3:yyyy-MM-dd HH:mm}",
				manifest.title,
				manifest.id,
				item.Entry.RootDirectory,
				item.LastWriteTime);
			_detailStatus.text = item.StatusText;
			_detailStatus.color = item.HasAudio && item.HasScore ? new Color32(126, 221, 166, 255) : new Color32(255, 184, 100, 255);
			UpdateBestResult(manifest);
			LoadJacket(item.Entry.JacketPath);
			LoadForm(manifest);
		}

		private void UpdateBestResult(CustomMusicScoreManifest manifest)
		{
			if (manifest != null && CustomMusicScorePlayHistoryStorage.TryLoadBestResult(manifest.id, out CustomMusicScorePlayHistoryRecord record))
			{
				SetBestResultText(record);
				return;
			}

			SetBestResultText(null);
		}

		private void SetBestResultText(CustomMusicScorePlayHistoryRecord record)
		{
			if (_bestResultLeftText == null || _bestResultRightText == null)
			{
				return;
			}

			if (record == null)
			{
				_bestResultLeftText.text = _selected == null ? string.Empty : "No results found.";
				_bestResultRightText.text = string.Empty;
				return;
			}

			_bestResultLeftText.text = string.Format(
				CultureInfo.InvariantCulture,
				"COMBO: {0}/{1}\nPERFECT: {2}\nGREAT: {3}",
				record.maxCombo,
				record.totalComboCount,
				record.perfectCount,
				record.greatCount);
			_bestResultRightText.text = string.Format(
				CultureInfo.InvariantCulture,
				"GOOD: {0}\nBAD: {1}\nMISS: {2}",
				record.goodCount,
				record.badCount,
				record.missCount);
		}

		private void CreateEntry()
		{
			CustomMusicScoreEntry entry = CustomMusicScoreManagerService.CreateNewEntry();
			_selected = entry == null ? null : new CustomMusicScoreManagerItem(
				entry,
				DateTime.Now,
				true,
				File.Exists(entry.ScorePath),
				File.Exists(entry.AudioPath),
				File.Exists(entry.JacketPath));
			RefreshList();
			SetStatus("Score created successfully.");
		}

		private void OpenEditor()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = CustomMusicScoreStorage.LoadEntry(_selected.Entry.RootDirectory);
			if (entry == null)
			{
				SetStatus("Unable to load the score.");
				RefreshList();
				return;
			}

			ScreenLayerMusicScoreMaker.BootArg bootArg = new ScreenLayerMusicScoreMaker.BootArg
			{
				musicId = entry.MusicId,
				difficulty = entry.Manifest.musicDifficultyType,
				vocalId = 0,
				baseMusicDifficultyId = -1,
				MusicScoreMakerData = entry.LoadScore(),
				LastSavedDataHash = null,
				CurrentMusicScoreScale = 1f,
				FromScreenType = MenuScreenType.MusicScoreMakerTop,
				CustomMusicScoreEntry = entry
			};

			ScreenManager.Instance?.PushUIScreen(MenuScreenType.MusicScoreMaker, bootArg, false);
		}

		private void PlaySelected()
		{
			PlaySelectedAsync(false).Forget();
		}

		private void AutoPlaySelected()
		{
			PlaySelectedAsync(true).Forget();
		}

		private void APAutoPlaySelected()
		{
			PlaySelectedAsync(true, true).Forget();
		}

		private async UniTask PlaySelectedAsync(bool isAuto, bool isAPAuto = false)
		{
			if (_selected?.Entry == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = SaveSelectedManifestFromForm(refreshList: false);
			entry ??= CustomMusicScoreStorage.LoadEntry(_selected.Entry.RootDirectory);
			if (entry == null)
			{
				SetStatus("Unable to load the score.");
				RefreshList();
				return;
			}

			if (!File.Exists(entry.ScorePath))
			{
				SetStatus("Score file not found.");
				return;
			}
			if (!File.Exists(entry.AudioPath))
			{
				SetStatus("Audio file not found.");
				return;
			}

			MusicScoreMakerData scoreData = entry.LoadScore();
			if (scoreData == null)
			{
				SetStatus("Unable to read the score file.");
				return;
			}
			if (!HasPlayableNotes(scoreData))
			{
				SetStatus("No playable notes found.");
				return;
			}

			SetStatus("Loading audio...");
			bool audioReady = await entry.RegisterAudioAsync(this.GetCancellationTokenOnDestroy());
			if (!audioReady)
			{
				SetStatus("Unable to load the audiio file.");
				return;
			}

			FreeLiveBootData bootData = CreateDirectPlayBootData(entry, scoreData, isAuto, isAPAuto);
			if (bootData == null)
			{
				SetStatus("Failed to create game launch data.");
				return;
			}

			UserDataManager.Instance.FreeLiveBootData = bootData;
			Sekai.Core.EntryPoint.PlayMode = Sekai.Core.PlayMode.SoloLive;
			LiveTransitioner.SafeForceFinish(null);
			ScreenManager.Instance?.PushUIScreen(MenuScreenType.LiveLoading, false);
			SetStatus(isAuto ? "Starting AUTO mode..." : "Starting game...");
		}

		private static bool HasPlayableNotes(MusicScoreMakerData data)
		{
			return data?.NoteList != null && data.NoteList.Exists(note => note != null);
		}

                private FreeLiveBootData CreateDirectPlayBootData(CustomMusicScoreEntry entry, MusicScoreMakerData scoreData, bool isAuto, bool isAPAuto)
                {
                        if (entry == null || scoreData == null)
                        {
                                return null;
                        }
			LiveSettingData liveSettingData = LiveSettingData.LoadFromStorage();
			LiveBundleBuildData liveBundleBuildData = Resources.Load<LiveBundleBuildData>(LiveConfig.ConfigBundleNamePath);
			MusicScore musicScore = scoreData.ToMusicScore(liveBundleBuildData, null, liveSettingData.IsMirror);
			int deckId = UserDataManager.Instance.SelectedDeckId;
			MasterMusicDifficulty difficulty = CreateDirectPlayDifficulty(entry, musicScore);
			string difficultyString = difficulty?.musicDifficulty ?? "master";
			MusicCategory musicCategory = ResolveDirectPlayMusicCategory(liveSettingData);

			// Matches the original manager play route: normal FreeLive, not editor test play.
			FreeLiveBootData bootData = new FreeLiveBootData(
				entry.MusicId,
				difficultyString,
				0,
				deckId,
				LivePlayMode.Free,
				LiveMusicData.CollaborationModeState.Off,
				musicCategory);

			bootData.LiveEventData = new LiveEventData(Array.Empty<IngameLotterySkill>(), Array.Empty<IngameComboCutin>(), deckId, isAuto);
			bootData.DeckData.TotalPowerIncludeBuff = ApplicationLocalSettings.LoadFromStorage().TotalPower;
			bootData.LiveSettingData = liveSettingData;
			bootData.MVQualityType = bootData.LiveSettingData?.QualityType ?? Sekai.MVQualityType.Default;
			bootData.MusicCategory = musicCategory;
			bootData.IsAuto = isAuto;
			bootData.IsAPAuto = isAPAuto;
			bootData.IsCustomMusicScore = true;
			bootData.IsOfficialMusicScore = false;
			bootData.ReturnScreenType = MenuScreenType.MusicScoreMakerTop;
			bootData.canSkipDisplayMusicInfo = false;
			bootData.ReleaseTransitionBeforeMusicStart = true;
			bootData.CustomMusicScoreId = entry.Manifest.id;
			bootData.CustomMusicScorePath = entry.RootDirectory;
			bootData.CustomMusicScoreTitle = entry.Manifest.scoreTitle;
			bootData.CustomMusicScoreAuthorName = entry.Manifest.userName;
			bootData.CustomMusicScoreCollaborationLabel = entry.Manifest.collaborationLabel;

			if (bootData.MusicData != null)
			{
				bootData.MusicData.Music = CreateDirectPlayMusic(entry);
				bootData.MusicData.Difficulty = difficulty;
				bootData.MusicData.Vocal = CreateDirectPlayVocal(entry);
				bootData.MusicData.Score = new MasterPlayLevelScore
				{
					liveType = LiveType.solo.ToString(),
					playLevel = entry.Manifest.playLevel,
					s = 1040000 + ((Mathf.Clamp(entry.Manifest.playLevel, 5, 40) - 5) * 5200),
					a = 840000 + ((Mathf.Clamp(entry.Manifest.playLevel, 5, 40) - 5) * 4200),
					b = 400000 + ((Mathf.Clamp(entry.Manifest.playLevel, 5, 40) - 5) * 2000),
					c = 20000 + ((Mathf.Clamp(entry.Manifest.playLevel, 5, 40) - 5) * 100)
				};
				bootData.MusicData.IsTestPlay = false;
				bootData.MusicData.IsUseCustomScore = true;
				bootData.MusicData.CustomPlayLevel = entry.Manifest.playLevel;
				bootData.MusicData.MusicScore = musicScore;
				bootData.MusicData.StartMusicTimeMs = 0L;
				bootData.MusicData.PlayStartEffectEnabled = true;
			}

			return bootData;
		}

		private static MusicCategory ResolveDirectPlayMusicCategory(LiveSettingData liveSettingData)
		{
			return liveSettingData?.UsesCustomMusicScore2DMVBackground == true
				? MusicCategory.mv_2d
				: MusicCategory.image;
		}

		private static MasterMusicDifficulty CreateDirectPlayDifficulty(CustomMusicScoreEntry entry, MusicScore musicScore)
		{
			return new MasterMusicDifficulty
			{
				id = MasterMusicDifficulty.INVALID_ID,
				musicId = entry.MusicId,
				musicDifficulty = NormalizeDifficulty(entry.Manifest.musicDifficultyType),
				playLevel = entry.Manifest.playLevel,
				totalNoteCount = LiveUtility.CalculateTotalComboCount(musicScore)
			};
		}

		private static MasterMusic CreateDirectPlayMusic(CustomMusicScoreEntry entry)
		{
			return new MasterMusic
			{
				id = entry.MusicId,
				title = entry.Manifest.title,
				lyricist = entry.Manifest.lyricist,
				composer = entry.Manifest.composer,
				arranger = entry.Manifest.arranger,
				assetbundleName = entry.AudioCueName,
				fillerSec = entry.Manifest.fillerSec,
				secForMusicScoreMaker = entry.MusicDurationSec,
				isAvailableForMusicScoreMaker = true
			};
		}

		private static MasterMusicVocal CreateDirectPlayVocal(CustomMusicScoreEntry entry)
		{
			return new MasterMusicVocal
			{
				id = 0,
				musicId = entry.MusicId,
				musicVocalType = MusicVocalType.original_song.ToString(),
				caption = entry.Manifest.singer,
				assetbundleName = entry.AudioCueName
			};
		}

		private static string NormalizeDifficulty(string difficulty)
		{
			return string.IsNullOrWhiteSpace(difficulty) || string.Equals(difficulty, "none", StringComparison.OrdinalIgnoreCase)
				? "master"
				: difficulty.ToLowerInvariant();
		}

		private void DuplicateSelected()
		{
			if (_selected == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = CustomMusicScoreManagerService.DuplicateEntry(_selected.Entry);
			_selected = entry == null ? null : new CustomMusicScoreManagerItem(entry, DateTime.Now, true, File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
			RefreshList();
			SetStatus("Score duplicated successfully.");
		}

		private void DeleteSelected()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

			CustomMusicScoreEntry entry = _selected.Entry;
			string title = string.IsNullOrWhiteSpace(entry.Manifest.scoreTitle) ? entry.Manifest.title : entry.Manifest.scoreTitle;
			Common2ButtonDialog dialog = ScreenManager.Instance?.Show2ButtonDialog<Common2ButtonDialog>(
				DialogType.Common2ButtonDialog,
				null,
				"WORD_DELETE",
				"WORD_CANCEL",
				() => ConfirmDeleteSelected(entry, title),
				null,
				DisplayLayerType.Layer_Dialog,
				DialogSize.Manual,
				true);
			if (dialog != null)
			{
				dialog.SetMessageBodyText("Do you want to delete (" + title + ")?\nThis action can't be undone.");
				return;
			}

			ConfirmDeleteSelected(entry, title);
		}

		private void ConfirmDeleteSelected(CustomMusicScoreEntry entry, string title)
		{
			if (entry == null)
			{
				return;
			}

			string deletedRoot = entry.RootDirectory;
			CustomMusicScoreManagerService.DeleteEntry(entry);
			if (_selected != null && string.Equals(_selected.Entry.RootDirectory, deletedRoot, StringComparison.OrdinalIgnoreCase))
			{
				_selected = null;
			}
			RefreshList();
			SetStatus(title + " Was deleted.");
		}

		private void ExportSelected()
		{
			if (_selected == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string defaultName = _selected.Entry.Manifest.scoreTitle + "_" + _selected.Entry.Manifest.id;
			string destination = SaveStandaloneFile("Export custom score.", CustomMusicScoreStorage.RootDirectory, defaultName, "zip");
			if (string.IsNullOrEmpty(destination))
			{
				return;
			}

			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry, destination);
			SetStatus(string.IsNullOrEmpty(path) ? "Export failed" : " Exported：" + path);
#elif UNITY_ANDROID || UNITY_IOS
			ExportSelectedNative();
#else
			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry);
			SetStatus(string.IsNullOrEmpty(path) ? "Export failed" : "Exported：" + path);
#endif
		}

		private void ImportEntry()
		{
#if UNITY_EDITOR || UNITY_STANDALONE
			CustomMusicScoreEntry entry = null;
			string path = PickStandaloneFile(
				"Import custom score ZIP.",
				string.Empty,
				new ExtensionFilter("Custom score ZIP", "zip"));
			if (!string.IsNullOrEmpty(path))
			{
				entry = CustomMusicScoreManagerService.ImportZip(path);
			}
			else
			{
				string folder = PickStandaloneFolder("Import custom score folder.", string.Empty);
				if (!string.IsNullOrEmpty(folder))
				{
					entry = CustomMusicScoreManagerService.ImportFolder(folder);
				}
			}
			ApplyImportedEntry(entry);
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				"Import custom score ZIP.",
				"Import cancelled or failed.",
				path => ApplyImportedEntry(CustomMusicScoreManagerService.ImportZip(path)),
				"zip");
			return;
#else
			SetStatus("Runtime import is not supported on this platfrom. Please copy the score manually.");
			return;
#endif
        }

        private void ApplyImportedEntry(CustomMusicScoreEntry entry)
		{
			if (entry != null)
			{
				_selected = new CustomMusicScoreManagerItem(entry, DateTime.Now, true, File.Exists(entry.ScorePath), File.Exists(entry.AudioPath), File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus("Score imported succesfully.");
			}
			else
			{
				SetStatus("Import cancelled of failed.");
			}
		}

		private void ReplaceSelectedAudio()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				"Import audio file.",
				string.Empty,
				new ExtensionFilter("Audio file", "ogg", "mp3", "wav"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus("Audio import cancelled.");
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceAudioFile, "Audio imported succesfully.");
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				"Import audio file.",
				"Audio import cancelled.",
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceAudioFile, "Audio imported successfully"),
				"ogg",
				"mp3",
				"wav");
#else
			SetStatus("Audio file imoprt is not supported on this platfrom. Please copy the file manually.");
#endif
		}

		private void ReplaceSelectedJacket()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				"Import Jacket file",
				string.Empty,
				new ExtensionFilter("Image file", "png", "jpg", "jpeg"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus("Jacket import cancelled.");
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceJacketFile, "Jacket imported successfully.");
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				"Import Jacket file.",
				"Jacket import cancelled.",
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceJacketFile, "Jacket imported succesfully."),
				"png",
				"jpg",
				"jpeg");
#else
			SetStatus("Jacket file import is not supported on this platfrom. Please copy the file manually.");
#endif
		}

		private void ReplaceSelectedScore()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				"Import Score file.",
				string.Empty,
				new ExtensionFilter("Score file", "json", "txt", "sus"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus("Score import cancelled.");
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceScoreFile, "Score imported successfully.");
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				"Import Score file.",
				"Score import cancelled.",
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceScoreFile, "Score imported successfully."),
				"json",
				"txt",
				"sus");
#else
			SetStatus("Score file import is not supported on this platfrom. Please copy the file manually.");
#endif
		}

		private void ReplaceSelectedVideo()
		{
			if (_selected?.Entry == null)
			{
				return;
			}

#if UNITY_EDITOR || UNITY_STANDALONE
			string path = PickStandaloneFile(
				"Import 2DMV Video",
				string.Empty,
				new ExtensionFilter("MP4 Video", "mp4"));
			if (string.IsNullOrEmpty(path))
			{
				SetStatus("2DMV import cancelled.");
				return;
			}

			ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceVideoFile, "2DMV imported successfully.");
#elif UNITY_ANDROID || UNITY_IOS
			PickNativeFile(
				"Import 2DMV Video",
				"2DMV import cancelled.",
				path => ReplaceSelectedFile(path, CustomMusicScoreManagerService.ReplaceVideoFile, "2DMV imported successfully."),
				"mp4");
#else
			SetStatus("2DMV video import is not supported on this platfrom. Please copy the file manually.");
#endif
		}

#if UNITY_EDITOR || UNITY_STANDALONE
		private static string PickStandaloneFile(string title, string directory, params ExtensionFilter[] filters)
		{
			string[] paths = StandaloneFileBrowser.OpenFilePanel(title, directory ?? string.Empty, filters, false);
			return paths != null && paths.Length > 0 ? paths[0] : string.Empty;
		}

		private static string PickStandaloneFolder(string title, string directory)
		{
			string[] paths = StandaloneFileBrowser.OpenFolderPanel(title, directory ?? string.Empty, false);
			return paths != null && paths.Length > 0 ? paths[0] : string.Empty;
		}

		private static string SaveStandaloneFile(string title, string directory, string defaultName, string extension)
		{
			return StandaloneFileBrowser.SaveFilePanel(title, directory ?? string.Empty, defaultName ?? string.Empty, extension);
		}
#endif

#if UNITY_ANDROID || UNITY_IOS
		private void ExportSelectedNative()
		{
			if (NativeFilePicker.IsFilePickerBusy())
			{
				SetStatus("The file picker is already open.");
				return;
			}

			string path = CustomMusicScoreManagerService.ExportZip(_selected.Entry);
			if (string.IsNullOrEmpty(path))
			{
				SetStatus("Export failed.");
				return;
			}

			if (!NativeFilePicker.CanExportFiles())
			{
				SetStatus("File export is not supported on this platfrom. Export location：" + path);
				return;
			}

			SetStatus("Please select an export destination...");
			NativeFilePicker.ExportFile(path, success =>
			{
				if (this == null)
				{
					return;
				}

				SetStatus(success ? "Exported：" + path : "Export cancelled of failed.");
			});
		}

		private void PickNativeFile(string title, string cancelStatus, Action<string> onPicked, params string[] extensions)
		{
			if (NativeFilePicker.IsFilePickerBusy())
			{
				SetStatus("The file picker is already open.");
				return;
			}

			SetStatus(title + "...");
			NativeFilePicker.PickFile(path =>
			{
				if (this == null)
				{
					return;
				}

				if (string.IsNullOrEmpty(path))
				{
					SetStatus(cancelStatus);
					return;
				}

				onPicked?.Invoke(path);
			}, CreateNativeFileTypes(extensions));
		}

		private static string[] CreateNativeFileTypes(params string[] extensions)
		{
#if UNITY_ANDROID
			// Android SAF filters by MIME rather than extension, and custom extensions
			// such as .sus are often greyed out. Let the picker show all files and
			// validate the selected extension in the import/replace service instead.
			return Array.Empty<string>();
#else
			if (extensions == null || extensions.Length == 0)
			{
				return Array.Empty<string>();
			}

			List<string> fileTypes = new List<string>();
			for (int i = 0; i < extensions.Length; i++)
			{
				string extension = extensions[i];
				if (string.IsNullOrWhiteSpace(extension))
				{
					continue;
				}

				extension = extension.Trim().TrimStart('.');
				AddNativeFileTypesForExtension(fileTypes, extension);
			}

			return fileTypes.ToArray();
#endif
		}

#if !UNITY_ANDROID
		private static void AddNativeFileTypesForExtension(List<string> fileTypes, string extension)
		{
			if (string.IsNullOrEmpty(extension))
			{
				return;
			}

			if (extension.IndexOf("/", StringComparison.Ordinal) >= 0)
			{
				AddNativeFileType(fileTypes, extension);
				return;
			}

			string fileType = NativeFilePicker.ConvertExtensionToFileType(extension);
			AddNativeFileType(fileTypes, fileType);
		}

		private static void AddNativeFileType(List<string> fileTypes, string fileType)
		{
			if (!string.IsNullOrEmpty(fileType) && !fileTypes.Contains(fileType))
			{
				fileTypes.Add(fileType);
			}
		}
#endif
#endif

		private void ReplaceSelectedFile(
			string sourcePath,
			Func<CustomMusicScoreEntry, string, CustomMusicScoreEntry> replaceFile,
			string successStatus)
		{
			try
			{
				CustomMusicScoreEntry entry = replaceFile(_selected.Entry, sourcePath);
				if (entry == null)
				{
					SetStatus("Import failed.");
					return;
				}

				_selected = new CustomMusicScoreManagerItem(
					entry,
					DateTime.Now,
					File.Exists(entry.ManifestPath),
					File.Exists(entry.ScorePath),
					File.Exists(entry.AudioPath),
					File.Exists(entry.JacketPath));
				RefreshList();
				SetStatus(successStatus + "：" + Path.GetFileName(sourcePath));
			}
			catch (Exception ex)
			{
				SetStatus(ex.Message);
			}
		}

		private void SaveSelectedManifest()
		{
			CustomMusicScoreEntry savedEntry = SaveSelectedManifestFromForm(refreshList: true);
			SetStatus(savedEntry != null ? "Settings saved successfully" : "Failed to save settings.");
		}

		private CustomMusicScoreEntry SaveSelectedManifestFromForm(bool refreshList)
		{
			if (_selected?.Entry == null)
			{
				return null;
			}

			CustomMusicScoreManifest manifest = _selected.Entry.Manifest;
			manifest.title = _titleInput.text;
			manifest.scoreTitle = _scoreTitleInput.text;
			manifest.userName = _userInput.text;
			manifest.composer = _composerInput.text;
			manifest.lyricist = _lyricistInput.text;
			manifest.arranger = _arrangerInput.text;
			manifest.singer = _singerInput.text;
			manifest.collaborationLabel = _collaborationLabelInput.text;
			manifest.description = _descriptionInput.text;
			manifest.musicDifficultyType = GetSelectedDifficultyType();
			manifest.audioFileName = Path.GetFileName(_audioInput.text);
			manifest.jacketFileName = Path.GetFileName(_jacketInput.text);
			manifest.scoreFileName = Path.GetFileName(_scoreInput.text);
			manifest.videoFileName = Path.GetFileName(_videoInput.text);
            string levelText = _levelInput.text.Trim();
            bool hasPlus = levelText.EndsWith("+");
            string levelDigits = hasPlus ? levelText.Substring(0, levelText.Length - 1).Trim() : levelText;
            if (int.TryParse(levelDigits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int level))
            {
                manifest.playLevel = level;
                manifest.levelSuffix = hasPlus ? "+" : string.Empty;
            }
            if (int.TryParse(_durationInput.text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int duration))
			{
				manifest.secForMusicScoreMaker = duration;
			}
			if (float.TryParse(_fillerInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float filler))
			{
				manifest.fillerSec = filler;
			}

			CustomMusicScoreEntry savedEntry = CustomMusicScoreManagerService.SaveManifest(_selected.Entry, manifest);
			if (savedEntry != null)
			{
				_selected = new CustomMusicScoreManagerItem(
					savedEntry,
					DateTime.Now,
					File.Exists(savedEntry.ManifestPath),
					File.Exists(savedEntry.ScorePath),
					File.Exists(savedEntry.AudioPath),
					File.Exists(savedEntry.JacketPath));
			}
			if (refreshList)
			{
				RefreshList();
			}
			return savedEntry;
		}

		private void LoadForm(CustomMusicScoreManifest manifest)
		{
			_titleInput.SetTextWithoutNotify(manifest.title);
			_scoreTitleInput.SetTextWithoutNotify(manifest.scoreTitle);
			_userInput.SetTextWithoutNotify(manifest.userName);
			_composerInput.SetTextWithoutNotify(manifest.composer);
			_lyricistInput.SetTextWithoutNotify(manifest.lyricist);
			_arrangerInput.SetTextWithoutNotify(manifest.arranger);
			_singerInput.SetTextWithoutNotify(manifest.singer);
			_collaborationLabelInput.SetTextWithoutNotify(manifest.collaborationLabel);
			_descriptionInput.SetTextWithoutNotify(manifest.description);
			SetDifficultyDropdownValue(manifest.musicDifficultyType);
            _levelInput.SetTextWithoutNotify(manifest.playLevel.ToString(CultureInfo.InvariantCulture) + (manifest.levelSuffix ?? string.Empty));
            _durationInput.SetTextWithoutNotify(manifest.secForMusicScoreMaker.ToString(CultureInfo.InvariantCulture));
			_fillerInput.SetTextWithoutNotify(manifest.fillerSec.ToString(CultureInfo.InvariantCulture));
			_audioInput.SetTextWithoutNotify(manifest.audioFileName);
			_jacketInput.SetTextWithoutNotify(manifest.jacketFileName);
			_scoreInput.SetTextWithoutNotify(manifest.scoreFileName);
			_videoInput.SetTextWithoutNotify(manifest.videoFileName);
		}

		private void ClearForm()
		{
			TMP_InputField[] inputs =
			{
				_titleInput, _scoreTitleInput, _userInput, _composerInput, _lyricistInput, _arrangerInput, _singerInput, _collaborationLabelInput, _descriptionInput, _levelInput,
				_durationInput, _fillerInput, _audioInput, _jacketInput, _scoreInput, _videoInput
			};
			foreach (TMP_InputField input in inputs)
			{
				input.SetTextWithoutNotify(string.Empty);
			}
			SetDifficultyDropdownValue("master");
		}

		private void SetFormInteractable(bool interactable)
		{
			TMP_InputField[] inputs =
			{
				_titleInput, _scoreTitleInput, _userInput, _composerInput, _lyricistInput, _arrangerInput, _singerInput, _collaborationLabelInput, _descriptionInput, _levelInput,
				_durationInput, _fillerInput, _audioInput, _jacketInput, _scoreInput, _videoInput
			};
			foreach (TMP_InputField input in inputs)
			{
				input.interactable = interactable;
			}
			_difficultyButton.interactable = interactable;
		}

		private string GetSelectedDifficultyType()
		{
			int index = _difficultyIndex;
			if (index < 0 || index >= DifficultyTypes.Length)
			{
				return "master";
			}
			return DifficultyTypes[index];
		}

		private void SetDifficultyDropdownValue(string difficultyType)
		{
			int index = GetDifficultyIndex(difficultyType);
			_difficultyIndex = index;
			if (_difficultyLabel != null)
			{
				_difficultyLabel.text = DifficultyDisplayNames[index];
			}
		}

		private static int GetDifficultyIndex(string difficultyType)
		{
			for (int i = 0; i < DifficultyTypes.Length; i++)
			{
				if (string.Equals(DifficultyTypes[i], difficultyType, StringComparison.OrdinalIgnoreCase))
				{
					return i;
				}
			}
			return 4;
		}

		private void LoadJacket(string path)
		{
			ClearLoadedJacket();
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				_jacketImage.sprite = null;
				_jacketImage.color = new Color32(42, 49, 58, 255);
				return;
			}

			byte[] bytes = File.ReadAllBytes(path);
			Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
			if (!texture.LoadImage(bytes))
			{
				Destroy(texture);
				return;
			}

			_jacketSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
			_jacketImage.sprite = _jacketSprite;
			_jacketImage.color = Color.white;
		}

		private void ClearLoadedJacket()
		{
			if (_jacketSprite == null)
			{
				return;
			}

			Texture texture = _jacketSprite.texture;
			Destroy(_jacketSprite);
			if (texture != null)
			{
				Destroy(texture);
			}
			_jacketSprite = null;
			if (_jacketImage != null)
			{
				_jacketImage.sprite = null;
			}
		}

		private void SetStatus(string message)
		{
			if (_statusText != null)
			{
				_statusText.text = message ?? string.Empty;
			}
		}

		private static TMP_InputField CreateInputField(Transform parent, string label, string placeholder)
		{
			Button actionButton;
			return CreateInputField(parent, label, placeholder, null, out actionButton);
		}

		private Button CreateDifficultySelector(Transform parent)
		{
			GameObject root = new GameObject("DifficultyInput", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.AddComponent<LayoutElement>();
			layoutElement.preferredHeight = 116f;
			layoutElement.minHeight = 116f;

			VerticalLayoutGroup vertical = root.AddComponent<VerticalLayoutGroup>();
			vertical.spacing = 12f;
			vertical.childControlWidth = true;
			vertical.childControlHeight = false;

			TextMeshProUGUI labelText = UI.CreateText("Label", root.transform, "Difficulty", 23, FontStyles.Bold, TextAlignmentOptions.Left);
			labelText.rectTransform.sizeDelta = new Vector2(0f, 30f);

			GameObject fieldObject = new GameObject("Field", typeof(RectTransform), typeof(Image), typeof(Button));
			fieldObject.transform.SetParent(root.transform, false);
			_difficultyFieldRect = fieldObject.GetComponent<RectTransform>();
			_difficultyFieldRect.sizeDelta = new Vector2(0f, 70f);
			Image fieldImage = fieldObject.GetComponent<Image>();
			fieldImage.color = new Color32(22, 26, 32, 255);

			Button button = fieldObject.GetComponent<Button>();
			button.targetGraphic = fieldImage;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			button.onClick.AddListener(CycleDifficulty);

			_difficultyLabel = UI.CreateText("Label", _difficultyFieldRect, string.Empty, 26, FontStyles.Normal, TextAlignmentOptions.Left);
			_difficultyLabel.raycastTarget = false;
			SetStretchOffsets(_difficultyLabel.rectTransform, 18f, 0f, 124f, 0f);

			TextMeshProUGUI hint = UI.CreateText("Hint", _difficultyFieldRect, "Change", 19, FontStyles.Bold, TextAlignmentOptions.Center);
			hint.raycastTarget = false;
			UI.SetAnchor(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(104f, 0f));
			SetDifficultyDropdownValue("master");
			return button;
		}

		private void CycleDifficulty()
		{
			_difficultyIndex = (_difficultyIndex + 1) % DifficultyTypes.Length;
			SetDifficultyDropdownValue(DifficultyTypes[_difficultyIndex]);
		}

		private static TMP_InputField CreateInputField(
			Transform parent,
			string label,
			string placeholder,
			UnityEngine.Events.UnityAction onClick,
			out Button actionButton)
		{
			actionButton = null;
			GameObject root = new GameObject(label + "Input", typeof(RectTransform));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.AddComponent<LayoutElement>();
			layoutElement.preferredHeight = 116f;
			layoutElement.minHeight = 116f;
			VerticalLayoutGroup vertical = root.AddComponent<VerticalLayoutGroup>();
			vertical.spacing = 12f;
			vertical.childControlWidth = true;
			vertical.childControlHeight = false;

			TextMeshProUGUI labelText = UI.CreateText("Label", root.transform, label, 23, FontStyles.Bold, TextAlignmentOptions.Left);
			labelText.rectTransform.sizeDelta = new Vector2(0f, 30f);

			GameObject fieldObject = new GameObject("Field", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
			fieldObject.transform.SetParent(root.transform, false);
			RectTransform fieldRect = fieldObject.GetComponent<RectTransform>();
			fieldRect.sizeDelta = new Vector2(0f, 70f);
			fieldObject.GetComponent<Image>().color = new Color32(22, 26, 32, 255);

			RectTransform textArea = CreateRect("Text Area", fieldRect);
			textArea.gameObject.AddComponent<RectMask2D>();
			SetStretchOffsets(textArea, 14f, 7f, onClick == null ? 14f : 126f, 7f);

			TextMeshProUGUI text = UI.CreateText("Text", textArea, string.Empty, 26, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(text.rectTransform, 4f, 0f, 4f, 0f);
			text.raycastTarget = false;

			TextMeshProUGUI placeholderText = UI.CreateText("Placeholder", textArea, placeholder, 26, FontStyles.Normal, TextAlignmentOptions.Left);
			SetStretchOffsets(placeholderText.rectTransform, 4f, 0f, 4f, 0f);
			placeholderText.color = new Color32(136, 146, 158, 180);
			placeholderText.raycastTarget = false;

			if (onClick != null)
			{
				GameObject actionObject = new GameObject("SelectButton", typeof(RectTransform), typeof(Image), typeof(Button));
				actionObject.transform.SetParent(fieldRect, false);
				RectTransform actionRect = actionObject.GetComponent<RectTransform>();
				UI.SetAnchor(actionRect, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-7f, 0f), new Vector2(110f, -14f));

				Image actionImage = actionObject.GetComponent<Image>();
				actionImage.color = new Color32(62, 78, 92, 255);
				actionButton = actionObject.GetComponent<Button>();
				actionButton.targetGraphic = actionImage;
				actionButton.transition = Selectable.Transition.ColorTint;
				ColorBlock colors = actionButton.colors;
				colors.normalColor = Color.white;
				colors.highlightedColor = new Color32(220, 238, 255, 255);
				colors.pressedColor = new Color32(180, 213, 242, 255);
				colors.disabledColor = new Color32(120, 126, 132, 120);
				actionButton.colors = colors;
				actionButton.onClick.AddListener(onClick);

				TextMeshProUGUI actionLabel = UI.CreateText("Label", actionRect, "Select", 20, FontStyles.Bold, TextAlignmentOptions.Center);
				actionLabel.enableWordWrapping = false;
				actionLabel.overflowMode = TextOverflowModes.Ellipsis;
				Stretch(actionLabel.rectTransform);
			}

			TMP_InputField input = fieldObject.GetComponent<TMP_InputField>();
			input.textViewport = textArea;
			input.textComponent = text;
			input.placeholder = placeholderText;
			input.targetGraphic = fieldObject.GetComponent<Image>();
			return input;
		}

		private static Button CreateFormButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
		{
			GameObject root = new GameObject(name + "Cell", typeof(RectTransform), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			LayoutElement layoutElement = root.GetComponent<LayoutElement>();
			layoutElement.preferredHeight = 86f;
			layoutElement.minHeight = 86f;

			GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
			buttonObject.transform.SetParent(root.transform, false);
			RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
			SetStretchOffsets(buttonRect, 0f, 10f, 0f, 10f);

			Image image = buttonObject.GetComponent<Image>();
			image.color = new Color32(54, 67, 80, 255);
			Button button = buttonObject.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			button.onClick.AddListener(onClick);

			TextMeshProUGUI text = UI.CreateText("Label", buttonRect, label, 20, FontStyles.Bold, TextAlignmentOptions.Center);
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			Stretch(text.rectTransform);
			return button;
		}

		private static Button CreateButton(string name, Transform parent, string label, UnityEngine.Events.UnityAction onClick, float width, float height, Color32? color = null)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
			root.transform.SetParent(parent, false);
			RectTransform rect = root.GetComponent<RectTransform>();
			rect.sizeDelta = new Vector2(width, height);
			LayoutElement layout = root.GetComponent<LayoutElement>();
			layout.preferredWidth = width;
			layout.preferredHeight = height;

			Image image = root.GetComponent<Image>();
			image.color = color ?? new Color32(54, 67, 80, 255);
			Button button = root.GetComponent<Button>();
			button.targetGraphic = image;
			button.transition = Selectable.Transition.ColorTint;
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color32(220, 238, 255, 255);
			colors.pressedColor = new Color32(180, 213, 242, 255);
			colors.disabledColor = new Color32(120, 126, 132, 120);
			button.colors = colors;
			button.onClick.AddListener(onClick);

			TextMeshProUGUI text = UI.CreateText("Label", rect, label, 20, FontStyles.Bold, TextAlignmentOptions.Center);
			text.enableWordWrapping = false;
			text.overflowMode = TextOverflowModes.Ellipsis;
			Stretch(text.rectTransform);
			return button;
		}

		private static ScrollRect CreateHorizontalScrollRect(string name, Transform parent, out RectTransform content)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
			root.transform.SetParent(parent, false);
			ScrollRect scrollRect = root.GetComponent<ScrollRect>();
			scrollRect.horizontal = true;
			scrollRect.vertical = false;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;

			RectTransform viewport = CreateRect("Viewport", root.transform);
			viewport.gameObject.AddComponent<RectMask2D>();
			Stretch(viewport);

			content = CreateRect("Content", viewport);
			content.anchorMin = new Vector2(0f, 0f);
			content.anchorMax = new Vector2(0f, 1f);
			content.pivot = new Vector2(0f, 0.5f);
			content.anchoredPosition = Vector2.zero;
			content.sizeDelta = Vector2.zero;

			HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
			layout.spacing = 12f;
			layout.padding = new RectOffset(0, 0, 7, 7);
			layout.childControlWidth = false;
			layout.childControlHeight = false;
			layout.childAlignment = TextAnchor.MiddleLeft;

			ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			scrollRect.viewport = viewport;
			scrollRect.content = content;
			return scrollRect;
		}

		private static ScrollRect CreateScrollRect(string name, Transform parent, out RectTransform content)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
			root.transform.SetParent(parent, false);
			ScrollRect scrollRect = root.GetComponent<ScrollRect>();

			Image viewportImage = CreateImage("Viewport", root.transform, new Color32(20, 24, 30, 255));
			Mask mask = viewportImage.gameObject.AddComponent<Mask>();
			mask.showMaskGraphic = false;
			RectTransform viewport = viewportImage.rectTransform;
			Stretch(viewport);

			content = CreateRect("Content", viewport);
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.anchoredPosition = Vector2.zero;
			content.sizeDelta = Vector2.zero;
			VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
			layout.spacing = 12f;
			layout.padding = new RectOffset(10, 10, 10, 10);
			layout.childControlWidth = true;
			layout.childControlHeight = false;
			ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			scrollRect.viewport = viewport;
			scrollRect.content = content;
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			scrollRect.scrollSensitivity = 0.1f;
			return scrollRect;
		}

		private static ScrollRect CreateMaskedScrollRect(string name, Transform parent, out RectTransform content)
		{
			GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect));
			root.transform.SetParent(parent, false);
			root.GetComponent<Image>().color = new Color32(24, 29, 36, 255);
			ScrollRect scrollRect = root.GetComponent<ScrollRect>();

			RectTransform viewport = CreateRect("Viewport", root.transform);
			viewport.gameObject.AddComponent<RectMask2D>();
			Stretch(viewport);

			content = CreateRect("Content", viewport);
			content.anchorMin = new Vector2(0f, 1f);
			content.anchorMax = new Vector2(1f, 1f);
			content.pivot = new Vector2(0.5f, 1f);
			content.anchoredPosition = Vector2.zero;
			content.sizeDelta = new Vector2(0f, 430f);

			scrollRect.viewport = viewport;
			scrollRect.content = content;
			scrollRect.horizontal = false;
			scrollRect.vertical = true;
			scrollRect.movementType = ScrollRect.MovementType.Clamped;
			return scrollRect;
		}

		private static RectTransform CreatePanel(string name, Transform parent, Color32 color)
		{
			Image image = CreateImage(name, parent, color);
			return image.rectTransform;
		}

		private static Image CreateImage(string name, Transform parent, Color32 color)
		{
			GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
			go.transform.SetParent(parent, false);
			Image image = go.GetComponent<Image>();
			image.color = color;
			return image;
		}

		private static RectTransform CreateRect(string name, Transform parent)
		{
			GameObject go = new GameObject(name, typeof(RectTransform));
			go.transform.SetParent(parent, false);
			return go.GetComponent<RectTransform>();
		}

		private static void Stretch(RectTransform rect)
		{
			UI.SetAnchor(rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		}

		private static void SetStretchOffsets(RectTransform rect, float left, float bottom, float right, float top)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, -top);
		}

		private static void SetStretchTop(RectTransform rect, float left, float top, float right, float height)
		{
			rect.anchorMin = new Vector2(0f, 1f);
			rect.anchorMax = new Vector2(1f, 1f);
			rect.pivot = new Vector2(0.5f, 1f);
			rect.offsetMin = new Vector2(left, -top - height);
			rect.offsetMax = new Vector2(-right, -top);
		}

		private static void SetStretchBottom(RectTransform rect, float left, float bottom, float right, float height)
		{
			rect.anchorMin = new Vector2(0f, 0f);
			rect.anchorMax = new Vector2(1f, 0f);
			rect.pivot = new Vector2(0.5f, 0f);
			rect.offsetMin = new Vector2(left, bottom);
			rect.offsetMax = new Vector2(-right, bottom + height);
		}
	}
}
