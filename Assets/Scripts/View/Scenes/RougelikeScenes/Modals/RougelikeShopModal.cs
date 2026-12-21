using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.Rougelike.Modals
{
    public class RougelikeShopModal : MonoBehaviour
    {

        public void Back()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(),LanguageKeys.RougelikeShopSubseneLeave.Text(),
                okText: LanguageKeys.RoguelikeLeaveBtn.Text(),
                cancelText:LanguageKeys.RoguelikeStayBtn.Text(),
                onOk: async () =>
                {
                    await LeaveNode();
                }, shouldCloseAfterOk: true);
        }
        
        private async Task LeaveNode()
        {
            await Common.gameConfig.Rougelike.LeaveNode();
            ModalController.Instance?.CloseModal();
        }
    }
}