using UnityEngine;

namespace Game
{
    public class GlassPiece : MonoBehaviour
    {
        // Start is called before the first frame update
        Collider _glassCollider;

        void Start()
        {
            _glassCollider = GetComponent<Collider>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.tag != "glass")
            {
                Physics.IgnoreCollision(collision.gameObject.GetComponent<Collider>(), _glassCollider);
            }
        }
    }
}
