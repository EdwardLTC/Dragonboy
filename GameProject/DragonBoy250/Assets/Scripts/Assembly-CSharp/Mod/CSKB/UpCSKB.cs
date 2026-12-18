using System;
using System.Collections.Generic;
using Mod.CustomPanel;

namespace Mod.CSKB
{
	internal class CSBKPanelItem
	{
		public string Name { get; set; }
		public string Description { get; set; }
		public Action OnClick { get; set; }
		public bool IsInput { get; set; }
	}

	public static class UpCSKB
	{
		const string RMS_ACTION_ON_FULL_BAG = "upcskb_action_on_full_bag";
		const string RMS_MONEY_TO_DEPOSIT = "upcskb_price_for_deposit";

		public static ActionOnFullBag actionOnFullBag = ActionOnFullBag.Sell;
		public static int moneyToDeposit = 400_000_000;

		static readonly List<CSBKPanelItem> panelItems = new List<CSBKPanelItem>();

		static UpCSKB()
		{
			LoadRMS();
		}

		internal static void ShowMenu()
		{
			LoadItems();

			CustomPanelMenu.Show(new CustomPanelMenuConfig
			{
				SetTabAction = SetTab,
				DoFireItemAction = DoFire,
				PaintTabHeaderAction = PaintTabHeader,
				PaintAction = Paint
			});
		}

		static void LoadItems()
		{

			panelItems.Clear();

			panelItems.Add(new CSBKPanelItem
			{
				Name = "Khi x999 cskb " + CurrentActionOnFullBagToString(),
				Description = "Hành động khi đủ 999 CSKB",
				OnClick = ApplyActionOnFullBag,
				IsInput = false
			});

			panelItems.Add(new CSBKPanelItem
			{
				Name = "Khi x99 cskb kí gửi với giá " + mSystem.numberTostring(moneyToDeposit),
				Description = "Nhập giá tiền kí gửi",
				OnClick = OpenTFInputMoneyToDeposit,
				IsInput = true
			});
		}

		static void SetTab(Panel p)
		{
			SetTabPanelTemplates.setTabListTemplate(p, panelItems);
		}

		static void DoFire(Panel panel)
		{
			InfoDlg.hide();
			if (panel.selected < 0 || panel.selected >= panelItems.Count)
				return;

			CSBKPanelItem item = panelItems[panel.selected];
			item.OnClick?.Invoke();
			if (!item.IsInput)
			{
				LoadItems();
				SetTab(panel);
			}
		}

		static void PaintTabHeader(Panel panel, mGraphics g)
		{
			PaintPanelTemplates.PaintTabHeaderTemplate(panel, g, "Up CSKB Settings");
		}

		static void Paint(Panel p, mGraphics g)
		{
			PaintPanelTemplates.PaintCollectionCaptionAndDescriptionTemplate(p, g, panelItems, x => x.Name, x => x.Description);
		}

		static string CurrentActionOnFullBagToString()
		{
			switch (actionOnFullBag)
			{
			case ActionOnFullBag.PutToBox:
				return "Chuyển vào rương";
			case ActionOnFullBag.Deposit:
				return "Kí gửi";
			case ActionOnFullBag.Sell:
				return "Bán vào cửa hàng";
			default:
				return "Không xác định";
			}
		}

		static void ApplyActionOnFullBag()
		{
			ApplyActionOnFullBag(
				(ActionOnFullBag)(((int)actionOnFullBag + 1) % Enum.GetValues(typeof(ActionOnFullBag)).Length),
				true,
				false
			);
		}

		static void ApplyActionOnFullBag(ActionOnFullBag action, bool saveRms, bool showInfo)
		{
			actionOnFullBag = action;
			switch (action)
			{
			case ActionOnFullBag.PutToBox:
				if (showInfo)
					GameScr.info1.addInfo("[Up CSKB] Khi túi đầy sẽ tự động chuyển vào rương", 0);
				break;
			case ActionOnFullBag.Deposit:
				if (showInfo)
					GameScr.info1.addInfo("[Up CSKB] Khi túi đầy sẽ tự động kí gửi", 0);
				break;
			case ActionOnFullBag.Sell:
				if (showInfo)
					GameScr.info1.addInfo("[Up CSKB] Khi túi đầy sẽ tự động bán vào cửa hàng", 0);
				break;
			}

			if (saveRms)
				ModStorage.WriteInt(RMS_ACTION_ON_FULL_BAG, (int)actionOnFullBag);
		}

		static void OpenTFInputMoneyToDeposit()
		{
			ChatTextField.gI().strChat = "Nhập giá kí gửi";
			ChatTextField.gI().tfChat.name = "Nhập giá kí gửi";
			ChatTextField.gI().tfChat.setIputType(TField.INPUT_TYPE_NUMERIC);
			GameCanvas.panel.isShow = false;
			ChatTextField.gI().startChat2(new UpCSKBChatHandler(), string.Empty);
		}

		internal static void ApplyMoneyToDeposit(int money, bool saveRms, bool showInfo)
		{
			moneyToDeposit = money;
			if (showInfo)
			{
				GameScr.info1.addInfo($"[Up CSKB] Số tiền kí gửi khi túi đầy: {mSystem.numberTostring(moneyToDeposit)}", 0);
			}
			if (saveRms)
			{
				ModStorage.WriteInt(RMS_MONEY_TO_DEPOSIT, moneyToDeposit);
			}
		}

		static void LoadRMS()
		{
			int savedAction = ModStorage.ReadInt(RMS_ACTION_ON_FULL_BAG, (int)ActionOnFullBag.Deposit);
			if (savedAction == (int)ActionOnFullBag.PutToBox || savedAction == (int)ActionOnFullBag.Deposit || savedAction == (int)ActionOnFullBag.Sell)
			{
				ApplyActionOnFullBag((ActionOnFullBag)savedAction, false, false);
			}
			else
			{
				ApplyActionOnFullBag(actionOnFullBag, true, false);
			}

			int savedMoney = ModStorage.ReadInt(RMS_MONEY_TO_DEPOSIT, moneyToDeposit);
			if (savedMoney > 0)
			{
				ApplyMoneyToDeposit(savedMoney, false, false);
			}
			else
			{
				ApplyMoneyToDeposit(savedAction, true, false);
			}
		}
	}

	internal class UpCSKBChatHandler : IChatable
	{
		public void onChatFromMe(string text, string to)
		{
			if (ChatTextField.gI().tfChat.getText() == null || ChatTextField.gI().tfChat.getText().Equals(string.Empty) || text.Equals(string.Empty))
			{
				ChatTextField.gI().isShow = false;
			}
			else if (ChatTextField.gI().strChat.Equals("Nhập giá kí gửi"))
			{
				try
				{
					int price = int.Parse(ChatTextField.gI().tfChat.getText());
					ApplyMoneyToDeposit(price, true, true);
				}
				catch
				{
					GameScr.info1.addInfo("Giá Không Hợp Lệ, Vui Lòng Nhập Lại!", 0);
				}
				ChatTextField.gI().ResetTF();
			}
		}

		public void onCancelChat()
		{
		}

		static void ApplyMoneyToDeposit(int money, bool saveRms, bool showInfo)
		{
			UpCSKB.ApplyMoneyToDeposit(money, saveRms, showInfo);
		}
	}
}
