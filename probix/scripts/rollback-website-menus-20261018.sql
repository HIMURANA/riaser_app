-- Puts the Website Management sidebar back exactly as it was before WebsiteMenuSeeder ran (18 Oct 2026).
-- It needs the three backup tables that were created in the same database right before the change:
--   bak_menus_20261018, bak_menu_group_20261018, bak_menu_permission_20261018
-- IMPORTANT: WebsiteMenuSeeder (Data/Seeders) runs once at startup and is gated on the menu group "website_properties".
-- This script deletes that group, so the next probix start would re-apply the reorganisation. To keep the old menus, deploy a probix
-- build without WebsiteMenuSeeder (remove its call in DbSeeder.SeedAsync) before restarting.
BEGIN TRAN;

-- 1) menus and permission rows that did not exist before
DELETE FROM menu_permission WHERE menu_id IN (SELECT Id FROM menus WHERE Id NOT IN (SELECT Id FROM bak_menus_20261018));
DELETE FROM menus WHERE Id NOT IN (SELECT Id FROM bak_menus_20261018);

-- 2) old routes, keys, names, order, group and visibility
UPDATE m SET m.name = b.name, m.serial_no = b.serial_no, m.icon = b.icon, m.content_key = b.content_key, m.is_menu = b.is_menu,
             m.route = b.route, m.is_parent = b.is_parent, m.parent_id = b.parent_id, m.group_id = b.group_id
FROM menus m JOIN bak_menus_20261018 b ON b.Id = m.Id;

-- 3) permission flags (the inherited grants go back to what they were)
UPDATE p SET p.is_read = b.is_read, p.is_write = b.is_write, p.is_delete = b.is_delete, p.is_print = b.is_print
FROM menu_permission p JOIN bak_menu_permission_20261018 b ON b.Id = p.Id;

-- 4) groups: original names / order, then drop the new ones (no menu points at them any more)
UPDATE g SET g.name = b.name, g.serial_no = b.serial_no, g.icon = b.icon
FROM menu_group g JOIN bak_menu_group_20261018 b ON b.Id = g.Id;
DELETE FROM menu_group WHERE Id NOT IN (SELECT Id FROM bak_menu_group_20261018);

COMMIT;

-- When you are sure you no longer need the way back, drop the backups:
--   DROP TABLE bak_menus_20261018; DROP TABLE bak_menu_group_20261018; DROP TABLE bak_menu_permission_20261018;
