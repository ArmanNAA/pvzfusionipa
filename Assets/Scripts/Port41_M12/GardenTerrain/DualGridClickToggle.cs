using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine;

namespace GardenTerrain
{
    public class DualGridClickToggle : MonoBehaviour
    {
        public DualGridTerrain terrain;
        public Camera inputCamera;
    
        private void Awake()
        {
            if (terrain == null) terrain = GetComponent<DualGridTerrain>();
            if (inputCamera == null) inputCamera = Camera.main;
        }

        private void Reset()
        {
            terrain = GetComponent<DualGridTerrain>();
            inputCamera = Camera.main;
        }

        public bool TryToggleAtScreenPosition(Vector2 screenPosition)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || terrain == null
                || !terrain.isActiveAndEnabled || terrain.logicMap == null
                || terrain.grass == null || terrain.soil == null)
                return false;
            Camera cam = inputCamera != null ? inputCamera : Camera.main;
            if (cam == null || !cam.pixelRect.Contains(screenPosition))
                return false;

            var map = terrain.logicMap;
            var plane = new Plane(map.transform.forward, map.CellToWorld(Vector3Int.zero));
            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (!plane.Raycast(ray, out float distance))
                return false;

            Vector3Int cell = map.WorldToCell(ray.GetPoint(distance));
            cell.z = 0;
            TileBase current = map.GetTile(cell);
            if (current != terrain.grass && current != terrain.soil)
                return false;

            return terrain.SetLogicalTile(cell, current == terrain.grass ? terrain.soil : terrain.grass);
        }

        private void Update()
        {
            if (GameAPP.theGameStatus != 0) return;
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touch.fingerId)))
                    TryToggleAtScreenPosition(touch.position);
            }
            else if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    TryToggleAtScreenPosition(Input.mousePosition);
            }
        }
}
}
