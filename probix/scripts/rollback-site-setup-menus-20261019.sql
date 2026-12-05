-- Puts the sidebar back as it was before WebsiteSiteMenuSeeder ran (19 Oct 2026): the "Old Site (legacy)" group and its 15 screens return,
-- "Website: Site Setup" and its three screens (Site Settings, Navigation, Page Texts) go away, group order is restored.
-- Needs the backup tables created right before the change: bak2_menus_20261019, bak2_menu_permission_20261019, bak2_menu_group_20261019.
-- NOTE: the matching admin screens were deleted from probix-app (banner section, how it works, loan pages, old forms, old jobs, CV bank, ...);
-- restore them from git if you really want the old links back. Also remove WebsiteSiteMenuSeeder from DbSeeder.SeedAsync and re-add the five
-- deleted rows (ids 200, 201, 202, 215, 218) to SeedData.Menus, otherwise the next probix start applies the change again.
BEGIN TRAN;
DELETE FROM menu_permission WHERE menu_id IN (SELECT Id FROM menus WHERE Id NOT IN (SELECT Id FROM bak2_menus_20261019));
DELETE FROM menus WHERE Id NOT IN (SELECT Id FROM bak2_menus_20261019);
SET IDENTITY_INSERT menu_group ON;
INSERT INTO menu_group (Id, name, serial_no, icon, content_key) SELECT Id, name, serial_no, icon, content_key FROM bak2_menu_group_20261019 b WHERE b.Id NOT IN (SELECT Id FROM menu_group);
SET IDENTITY_INSERT menu_group OFF;
SET IDENTITY_INSERT menus ON;
INSERT INTO menus SELECT * FROM bak2_menus_20261019 b WHERE b.Id NOT IN (SELECT Id FROM menus);
SET IDENTITY_INSERT menus OFF;
SET IDENTITY_INSERT menu_permission ON;
INSERT INTO menu_permission SELECT * FROM bak2_menu_permission_20261019 b WHERE b.Id NOT IN (SELECT Id FROM menu_permission);
SET IDENTITY_INSERT menu_permission OFF;
UPDATE g SET g.name = b.name, g.serial_no = b.serial_no, g.icon = b.icon FROM menu_group g JOIN bak2_menu_group_20261019 b ON b.Id = g.Id;
DELETE FROM menu_group WHERE Id NOT IN (SELECT Id FROM bak2_menu_group_20261019);
COMMIT;
