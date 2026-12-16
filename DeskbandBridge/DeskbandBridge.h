#pragma once

//namespace Constants {
//	const int MAGIC_NUMBER = 42;
//}

#define DESKBAND_CONTROLS_ASSEMBLY_COPYRIGHT "Copyright (c) Eldarien (" __DATE__ ")"
#define DESKBAND_CONTROLS_VERSION "3.7.2" // Always use 3 numbers version (e.g. xx.y.z)
#define DESKBAND_CONTROLS_TITLE "Deskband Controls"
#define DESKBAND_CONTROLS_ABOUT_TEXT "(c) Eldarien\n" \
									 "https://hydrogenaud.io/index.php/topic,78234.0.html\n" \
									 "Build date and time: " __DATE__ " " __TIME__

#define FOOBAR_PLUGIN_MSGWINDOW_CLASS "FoobarDeskbandControlsWndClass"
#define FOOBAR_PLUGIN_MSGWINDOW_TITLE "FooDeskbandMsgWindow"

#define DESKBAND_GUID "9690ED28-CD24-4534-B380-77103A4E7774"
#define DESKBAND_MSGWINDOW_TITLE "DeskbandControlsMsgWindow"

#define FOOBAR_PLUGIN_CMD_ResendLastState 1
#define FOOBAR_PLUGIN_CMD_ResendLastNonTrackState 2

#define FOOBAR_PLUGIN_CMD_PlayPause 10
#define FOOBAR_PLUGIN_CMD_Stop 11
#define FOOBAR_PLUGIN_CMD_Previous 12
#define FOOBAR_PLUGIN_CMD_Next 13
#define FOOBAR_PLUGIN_CMD_ToggleSAC 14
#define FOOBAR_PLUGIN_CMD_Random 15

#define FOOBAR_PLUGIN_CMD_FormatString 100
#define FOOBAR_PLUGIN_CMD_Seek 101
#define FOOBAR_PLUGIN_CMD_Volume 102
#define FOOBAR_PLUGIN_CMD_Activate 104
#define FOOBAR_PLUGIN_CMD_GetVersion 105
#define FOOBAR_PLUGIN_CMD_SetPlaylistFormat 106
#define FOOBAR_PLUGIN_CMD_StartPlaylistIndex 107
#define FOOBAR_PLUGIN_CMD_RequestVisualizationData 108

#define DESKBAND_CMD_Show 1
#define DESKBAND_CMD_Hide 2
#define DESKBAND_CMD_Text 10
#define DESKBAND_CMD_TrackLength 11
#define DESKBAND_CMD_TrackTime 12
#define DESKBAND_CMD_PauseState 13
#define DESKBAND_CMD_Stop 14
#define DESKBAND_CMD_VolumeLevel 15
#define DESKBAND_CMD_StopAfterCurrentState 16
#define DESKBAND_CMD_AlbumArt 17
#define DESKBAND_CMD_Version 19
#define DESKBAND_CMD_Playlist 20
#define DESKBAND_CMD_VisualizationData 21
