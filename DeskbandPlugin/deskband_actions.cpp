#include "stdafx.h"
#include "deskband_actions.h"

namespace deskband_actions
{
	static double last_length = 0.0;
	static float last_volume = 0.0;
	static float last_volume_step = 0.0;
	static bool last_stop_after_current_state = false;
	static void* last_album_art_buffer = NULL;
	static t_size last_album_art_buffer_size = 0;
	static bool last_album_art_stub = false;

	//static pfc::string_list_impl* last_playlist = NULL;
	//static size_t last_playlist_current_index = 0;
	static pfc::string8* playlist_format = NULL;
	static t_size last_playlist_current_index = 0;
	static t_size last_playlist = 0;

	// Wire format: the deskband (C#) reads lengths, counts and indexes as 32 bit integers and
	// audio samples as 32 bit floats. t_size and audio_sample are 64 bit wide in x64 builds,
	// so never write them directly to WM_COPYDATA buffers, use wire_size and float instead.
	typedef t_uint32 wire_size;

	void send_command(int cmd, PVOID data, size_t size)
	{
		HWND dw = FindWindow(NULL, TEXT(DESKBAND_MSGWINDOW_TITLE));
		if (dw != NULL)
		{
			COPYDATASTRUCT cds;
			cds.dwData = cmd;
			cds.cbData = (DWORD)size;
			cds.lpData = data;
			SendMessage(dw, WM_COPYDATA, (WPARAM)core_api::get_main_window(), (LPARAM)&cds);
		}
	}

	void show()
	{
		send_command(DESKBAND_CMD_Show, NULL, 0);
	}

	void hide()
	{
		send_command(DESKBAND_CMD_Hide, NULL, 0);
	}

	void send_track_length(double length)
	{
		last_length = length;
		send_command(DESKBAND_CMD_TrackLength, &length, sizeof(length));
	}

	void send_track_time(double time)
	{
		send_command(DESKBAND_CMD_TrackTime, &time, sizeof(time));
	}

	void send_track_text(GUID id, pfc::string8 text)
	{
		const char *textPtr = text.get_ptr();
		wire_size textLen = (wire_size)strlen(textPtr);
		size_t size = sizeof(GUID) + sizeof(textLen) + textLen + 1;

		char *data = (char *)malloc(size);
		memcpy(data, &id, sizeof(GUID));
		memcpy(data + sizeof(GUID), &textLen, sizeof(textLen));
		memcpy(data + sizeof(GUID) + sizeof(textLen), textPtr, textLen);

		send_command(DESKBAND_CMD_Text, data, size);

		free(data);
	}

	void set_playlist_format(char* fmt, t_size len)
	{
		if (playlist_format != NULL)
		{
			delete playlist_format;
			playlist_format = NULL;
		}
		playlist_format = new pfc::string8(fmt, len);
	}

	void handle_playlist_change()
	{
		static_api_ptr_t<playlist_manager> pm;
		t_size playlist = pm->get_playing_playlist();
		if (playlist == pfc_infinite)
			return;

		if (playlist_format == NULL)
			return;

		last_playlist = playlist;

		service_ptr_t<titleformat_object> format;
		static_api_ptr_t<titleformat_compiler>()->compile(format, *playlist_format);

		bit_array_true t;
		metadb_handle_list meta_list;
		pm->playlist_get_items(playlist, meta_list, t);

		pfc::string_list_impl formatted_list;
		t_size meta_count = meta_list.get_count();
		for (t_size index = 0; index < meta_count; index++)
		{
			metadb_handle_ptr item = meta_list.get_item(index);
			pfc::string8 text;
			item->format_title(NULL, text, format, NULL);
			formatted_list.add_item(text);
		}

		static_api_ptr_t<playback_control> control;
		metadb_handle_ptr current_item;
		control->get_now_playing(current_item);
		t_size current_index = current_item.is_valid() ? meta_list.find_item(current_item) : 0;
		last_playlist_current_index = current_index;

		t_size count = formatted_list.get_count();
		t_size total_len = 0;
		for (t_size index = 0; index < count; index++)
		{
			auto item = formatted_list.get_item(index);
			total_len += strlen(item);
		}

		t_size size = sizeof(wire_size) * 2 + sizeof(wire_size) * count + total_len + 1; // current_index, count, [] of len:text
		char *data = (char *)malloc(size);
		char *p = data;

		wire_size wire_index = (wire_size)current_index; // pfc_infinite (item not found) becomes -1 on the C# side
		memcpy(p, &wire_index, sizeof(wire_size)); // current_index
		p += sizeof(wire_size);

		wire_size wire_count = (wire_size)count;
		memcpy(p, &wire_count, sizeof(wire_size)); // count
		p += sizeof(wire_size);

		for (t_size index = 0; index < count; index++)
		{
			auto item = formatted_list.get_item(index);
			wire_size len = (wire_size)strlen(item);

			memcpy(p, &len, sizeof(wire_size)); // len
			p += sizeof(wire_size);

			memcpy(p, item, len); // string bytes
			p += len;
		}

		send_command(DESKBAND_CMD_Playlist, data, size);

		free(data);
	}

	void handle_playlist_reorder(const t_size* p_order, t_size p_count)
	{
		for (int i = 0; i < p_count; i++)
		{
			if (i == last_playlist)
			{
				last_playlist = p_order[i];
				break;
			}
		}
	}

	void handle_playlist_removed(t_size p_old_count, t_size p_new_count)
	{
		if (p_new_count == 0)
		{
			last_playlist = pfc_infinite;
			return;
		}

		if (p_new_count < p_old_count && last_playlist >= p_new_count)
		{
			last_playlist -= p_old_count - p_new_count;
		}
	}

	t_size get_last_playlist_current_index()
	{
		return last_playlist_current_index;
	}

	t_size get_last_playlist()
	{
		return last_playlist;
	}

	void send_pause_state(bool state)
	{
		int data = state ? 1 : 0;
		send_command(DESKBAND_CMD_PauseState, &data, sizeof(data));
	}

	void send_stop()
	{
		send_command(DESKBAND_CMD_Stop, NULL, 0);
	}

	void send_track_volume(float volume, float step)
	{
		last_volume = volume;
		last_volume_step = step;
		float data[] = { volume, step };
		send_command(DESKBAND_CMD_VolumeLevel, &data, sizeof(data));
	}

	void send_stop_after_current(bool state)
	{
		last_stop_after_current_state = state;

		int data = state ? 1 : 0;
		send_command(DESKBAND_CMD_StopAfterCurrentState, &data, sizeof(data));
	}

	void send_album_art(const void *art, t_size len, bool stub)
	{
		if (last_album_art_buffer != NULL && (art == NULL || art != NULL && art != last_album_art_buffer))
		{
			free(last_album_art_buffer);
			last_album_art_buffer = NULL;
		}

		if (art != NULL && len > 0)
		{
			if (last_album_art_buffer == NULL)
			{
				last_album_art_buffer = malloc(len);
				memcpy(last_album_art_buffer, art, len);
				last_album_art_buffer_size = len;
				last_album_art_stub = stub;
			}

			wire_size wire_len = (wire_size)len;
			size_t size = sizeof(wire_len) + len + sizeof(stub);
			char *data = (char *)malloc(size);
			memcpy(data, &wire_len, sizeof(wire_len));
			memcpy(data + sizeof(wire_len), art, len);
			memcpy(data + sizeof(wire_len) + len, &stub, sizeof(stub));

			send_command(DESKBAND_CMD_AlbumArt, data, size);

			free(data);
		}
	}

	void resend_last_state()
	{
		send_track_length(last_length);
		send_track_volume(last_volume, last_volume_step);
		send_stop_after_current(last_stop_after_current_state);
		send_album_art(last_album_art_buffer, last_album_art_buffer_size, last_album_art_stub);

		handle_playlist_change();
	}

	void resend_last_nontrack_state()
	{
		send_track_volume(last_volume, last_volume_step);
		send_stop_after_current(last_stop_after_current_state);
		send_album_art(last_album_art_buffer, last_album_art_buffer_size, last_album_art_stub);

		handle_playlist_change();
	}

	void send_version()
	{
		const char *textPtr = DESKBAND_CONTROLS_VERSION;
		wire_size textLen = (wire_size)strlen(textPtr);
		size_t size = sizeof(textLen) + textLen + 1;

		char *data = (char *)malloc(size);
		memcpy(data, &textLen, sizeof(textLen));
		memcpy(data + sizeof(textLen), textPtr, textLen);

		send_command(DESKBAND_CMD_Version, data, size);

		free(data);
	}

	static service_ptr_t<visualisation_stream_v3> vis_stream;

	void initialize_vis_stream()
	{
		visualisation_manager::get()->create_stream(vis_stream, visualisation_manager::KStreamFlagNewFFT);
	}

	void send_visualization_data()
	{
		double time;
		if (vis_stream->get_absolute_time(time))
		{
			audio_chunk_impl chunk;

			double length = (double)12 * 1e-3;
			vis_stream->get_chunk_absolute(chunk, time, length);

			t_uint32 channel_count = chunk.get_channel_count();
			t_uint32 sample_count = (t_uint32)chunk.get_sample_count();
			const audio_sample* samples = chunk.get_data();

			// size = channel_count + sample_count + samples
			size_t size = sizeof(t_uint32) + sizeof(t_uint32) + sizeof(float) * sample_count;
			char* data = (char*)malloc(size);
			memcpy(data, &channel_count, sizeof(t_uint32));
			memcpy(data + sizeof(t_uint32), &sample_count, sizeof(t_uint32));
			audio_math::convert(samples, (float*)(data + sizeof(t_uint32) + sizeof(t_uint32)), sample_count); // audio_sample is double in x64 builds

			send_command(DESKBAND_CMD_VisualizationData, data, size);

			free(data);
		}
	}
};