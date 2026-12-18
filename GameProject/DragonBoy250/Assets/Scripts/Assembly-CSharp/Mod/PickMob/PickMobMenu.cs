using System;
using System.Collections.Generic;
using Mod.CustomPanel;
using Mod.R;

namespace Mod.PickMob
{
    internal class PickMobPanelItem
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Action OnClick { get; set; }
    }

    internal static class PickMobMenu
    {
        static readonly List<PickMobPanelItem> panelItems = new List<PickMobPanelItem>();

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

            Mob mobFocus = Char.myCharz().mobFocus;
            ItemMap itemFocus = Char.myCharz().itemFocus;
            SkillTemplate mySkillTemplate = Char.myCharz().myskill.template;

            panelItems.Add(new PickMobPanelItem
            {
                Name = $"Auto đổi khu khi hết quái: {(PickMobConfig.IsAutoChangeZone ? "Bật" : "Tắt")}",
                Description = "Automatically change zone when no monsters are available",
                OnClick = () =>
                {
                    PickMobConfig.SetAutoChangeZone(!PickMobConfig.IsAutoChangeZone);
                }
            });

            panelItems.Add(new PickMobPanelItem
            {
                Name = $"Ưu tiên khu: {(PickMobConfig.IsPriorityZone ? "Bật" : "Tắt")}",
                Description = "Prioritize certain zones when auto changing",
                OnClick = () =>
                {
                    PickMobConfig.SetPriorityZone(!PickMobConfig.IsPriorityZone);
                }
            });

            panelItems.Add(new PickMobPanelItem
            {
                Name = $"Auto hợp thể: {(PickMobConfig.IsAutoFusion ? "Bật" : "Tắt")}",
                Description = "Automatically fuse when conditions are met",
                OnClick = () =>
                {
                    PickMobConfig.SetAutoFusion(!PickMobConfig.IsAutoFusion);
                }
            });

            bool skillInList = PickMobConfig.IdSkillsTanSat.Contains(mySkillTemplate.id);
            panelItems.Add(new PickMobPanelItem
            {
                Name = skillInList
                    ? string.Format(Strings.pickMobRemoveFromSkillList, mySkillTemplate.name)
                    : string.Format(Strings.pickMobAddToSkillList, mySkillTemplate.name),
                Description = skillInList
                    ? $"Xóa \"{mySkillTemplate.name}\" danh sách kĩ năng tàn sát"
                    : $"Thêm \"{mySkillTemplate.name}\" danh sách kĩ năng tàn sát",
                OnClick = PickMobCommands.ToggleSelectedSkillForSlaughter
            });

            panelItems.Add(new PickMobPanelItem
            {
                Name = Strings.pickMobResetSkillListToDefault,
                Description = Strings.pickMobResetSkillListToDefault,
                OnClick = PickMobCommands.SaveCurrentSkillListAsDefault
            });

            panelItems.Add(new PickMobPanelItem
            {
                Name = Strings.pickMobResetItemListToDefault,
                Description = Strings.pickMobResetItemListToDefault,
                OnClick = PickMobCommands.ResetItemFilterToDefault
            });

            panelItems.Add(new PickMobPanelItem
            {
                Name = Strings.pickMobViewSkillList,
                Description = Strings.pickMobViewSkillList,
                OnClick = () =>
                {
                    string infoskill = Strings.pickMobSkillList + ": ";
                    foreach (sbyte skillid in PickMobConfig.IdSkillsTanSat)
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            SkillTemplate template = Char.myCharz().nClass.skillTemplates[i];
                            if (template.id == skillid)
                            {
                                infoskill += $"{template.name} [{skillid}]";
                                goto here;
                            }
                        }
                    }
                here:
                    GameCanvas.startOKDlg(infoskill);
                }
            });

            if (mobFocus != null || itemFocus != null)
            {
                string toggleIdTitle;
                string toggleIdDesc;
                if (mobFocus != null)
                {
                    bool isInList = PickMobConfig.IdMobsTanSat.Contains(mobFocus.mobId);
                    toggleIdTitle = isInList
                        ? string.Format(Strings.pickMobRemoveMobIdFromList, mobFocus.mobId)
                        : string.Format(Strings.pickMobAddMobIdToList, mobFocus.mobId);
                    toggleIdDesc = isInList
                        ? $"Remove mob ID {mobFocus.mobId} from slaughter list"
                        : $"Add mob ID {mobFocus.mobId} to slaughter list";
                }
                else
                {
                    bool isInList = PickMobConfig.IdItemPicks.Contains(itemFocus.template.id);
                    toggleIdTitle = isInList
                        ? string.Format(Strings.pickMobRemoveFromList, itemFocus.template.name)
                        : string.Format(Strings.pickMobAddToList, itemFocus.template.name);
                    toggleIdDesc = isInList
                        ? $"Remove \"{itemFocus.template.name}\" from auto pick list"
                        : $"Add \"{itemFocus.template.name}\" to auto pick list";
                }

                panelItems.Add(new PickMobPanelItem
                {
                    Name = toggleIdTitle,
                    Description = toggleIdDesc,
                    OnClick = PickMobCommands.ToggleSelectedMob
                });

            }

            string toggleTypeTitle;
            string toggleTypeDesc;
            if (mobFocus != null)
            {
                bool isInList = PickMobConfig.TypeMobsTanSat.Contains(mobFocus.getTemplate().mobTemplateId);
                toggleTypeTitle = isInList
                    ? string.Format(Strings.pickMobRemoveFromList, mobFocus.getTemplate().name)
                    : string.Format(Strings.pickMobAddToList, mobFocus.getTemplate().name);
                toggleTypeDesc = isInList
                    ? $"Remove \"{mobFocus.getTemplate().name}\" type from slaughter list"
                    : $"Add \"{mobFocus.getTemplate().name}\" type to slaughter list";
            }
            else
            {
                bool isInList = PickMobConfig.TypeItemPicks.Contains(itemFocus.template.type);
                toggleTypeTitle = isInList
                    ? string.Format(Strings.pickMobRemoveItemTypeFromList, itemFocus.template.type)
                    : string.Format(Strings.pickMobAddItemTypeToList, itemFocus.template.type);
                toggleTypeDesc = isInList
                    ? $"Remove item type {itemFocus.template.type} from auto pick list"
                    : $"Add item type {itemFocus.template.type} to auto pick list";
            }

            panelItems.Add(new PickMobPanelItem
            {
                Name = toggleTypeTitle,
                Description = toggleTypeDesc,
                OnClick = PickMobCommands.ToggleSelectedMob
            });

            if (PickMobConfig.IdMobsTanSat.Count + PickMobConfig.TypeMobsTanSat.Count > 0)
            {
                panelItems.Add(new PickMobPanelItem
                {
                    Name = Strings.pickMobClearMonsterList,
                    Description = Strings.pickMobClearMonsterList,
                    OnClick = PickMobCommands.ClearMonsterToFightList
                });
            }

            if (PickMobConfig.IdMobsTanSat.Count + PickMobConfig.TypeMobsTanSat.Count > 0)
            {
                panelItems.Add(new PickMobPanelItem
                {
                    Name = Strings.pickMobViewMonsterList,
                    Description = Strings.pickMobViewMonsterList,
                    OnClick = () =>
                    {
                        string infoMob = Strings.pickMobMonsterIdList + ": ";
                        if (PickMobConfig.IdMobsTanSat.Count > 0)
                        {
                            foreach (int mobId in PickMobConfig.IdMobsTanSat)
                                infoMob += mobId + ", ";
                            infoMob = infoMob.Remove(infoMob.LastIndexOf(','), 2);
                        }
                        else
                            infoMob += Strings.empty;
                        infoMob += $"\n{Strings.pickMobMonsterTypeList}: ";
                        if (PickMobConfig.TypeMobsTanSat.Count > 0)
                        {
                            foreach (int mobType in PickMobConfig.TypeMobsTanSat)
                                infoMob += $"{Mob.arrMobTemplate[mobType].name} [{mobType}], ";
                            infoMob = infoMob.Remove(infoMob.LastIndexOf(','), 2);
                        }
                        else
                            infoMob += Strings.empty;
                        GameCanvas.startOKDlg(infoMob);
                    }
                });
            }

            if (PickMobConfig.IdItemPicks.Count + PickMobConfig.TypeItemPicks.Count + PickMobConfig.IdItemBlocks.Count + PickMobConfig.TypeItemBlocks.Count > 0)
            {
                panelItems.Add(new PickMobPanelItem
                {
                    Name = Strings.pickMobViewItemList,
                    Description = Strings.pickMobViewItemList,
                    OnClick = () =>
                    {
                        string infoItem = Strings.pickMobAutoPickItemList + ": ";
                        if (PickMobConfig.IdItemPicks.Count > 0)
                        {
                            foreach (short itemIdPick in PickMobConfig.IdItemPicks)
                                infoItem += $"{ItemTemplates.get(itemIdPick).name} [{itemIdPick}], ";
                            infoItem = infoItem.Remove(infoItem.LastIndexOf(','), 2);
                        }
                        else
                            infoItem += Strings.empty;
                        infoItem += $"\n{Strings.pickMobAutoPickItemTypeList}: ";
                        if (PickMobConfig.TypeItemPicks.Count > 0)
                        {
                            foreach (sbyte itemTypePick in PickMobConfig.TypeItemPicks)
                                infoItem += itemTypePick + ", ";
                            infoItem = infoItem.Remove(infoItem.LastIndexOf(','), 2);
                        }
                        else
                            infoItem += Strings.empty;
                        infoItem += $"\n{Strings.pickMobDontPickItemList}: ";
                        if (PickMobConfig.IdItemBlocks.Count > 0)
                        {
                            foreach (short itemIdBlock in PickMobConfig.IdItemBlocks)
                                infoItem += $"{ItemTemplates.get(itemIdBlock).name} [{itemIdBlock}], ";
                            infoItem = infoItem.Remove(infoItem.LastIndexOf(','), 2);
                        }
                        else
                            infoItem += Strings.empty;
                        infoItem += $"\n{Strings.pickMobDontPickItemTypeList}: ";
                        if (PickMobConfig.TypeItemBlocks.Count > 0)
                        {
                            foreach (sbyte itemTypeBlock in PickMobConfig.TypeItemBlocks)
                                infoItem += itemTypeBlock + ", ";
                            infoItem = infoItem.Remove(infoItem.LastIndexOf(','), 2);
                        }
                        else
                            infoItem += Strings.empty;
                        GameCanvas.startOKDlg(infoItem);
                    }
                });
            }
        }

        static void Paint(Panel panel, mGraphics g)
        {
            PaintPanelTemplates.PaintCollectionCaptionAndDescriptionTemplate(panel, g, panelItems, x => x.Name, x => x.Description);
        }

        static void PaintTabHeader(Panel panel, mGraphics g)
        {
            PaintPanelTemplates.PaintTabHeaderTemplate(panel, g, "PickMob Settings");
        }

        static void SetTab(Panel panel)
        {
            SetTabPanelTemplates.setTabListTemplate(panel, panelItems);
        }

        static void DoFire(Panel panel)
        {
            InfoDlg.hide();
            if (panel.selected < 0 || panel.selected >= panelItems.Count)
                return;

            PickMobPanelItem item = panelItems[panel.selected];
            item.OnClick?.Invoke();

            LoadItems();
            SetTab(panel);
        }
    }

}
